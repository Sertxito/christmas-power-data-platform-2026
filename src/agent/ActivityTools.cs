using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.AI;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;

namespace ScienceActivityAgent.Agent;

// Herramientas de recuperación. Se crean por solicitud para compartir el mismo presupuesto de llamadas.
public sealed class ActivityTools(IExperimentCatalog catalog, ToolBudget budget)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(SearchExperiments, name: "search_experiments"),
        AIFunctionFactory.Create(GetExperimentDetails, name: "get_experiment_details"),
    ];

    [Description("Busca experimentos revisados en el catálogo científico, filtrados por edad, usando búsqueda híbrida en Azure AI Search.")]
    public async Task<string> SearchExperiments(
        [Description("Tema de la actividad, por ejemplo volcanes o electricidad estática.")] string topic,
        [Description("Edad de los participantes en años.")] int age,
        [Description("Número de participantes.")] int participants,
        [Description("Duración total de la actividad en minutos.")] int durationMinutes,
        [Description("Restricciones opcionales indicadas por el usuario.")] string? constraints = null,
        [Description("Máximo de resultados, entre 1 y 5.")] int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        using var activity = StartTool("search_experiments");
        if (!budget.TryConsume())
        {
            return LimitReached(activity);
        }

        try
        {
            var query = new ExperimentSearchQuery(topic, age, participants, durationMinutes, constraints, Math.Clamp(maxResults, 1, 5));
            var hits = await catalog.SearchAsync(query, cancellationToken);
            activity?.SetTag("tool.result_count", hits.Count);
            return JsonSerializer.Serialize(new { results = hits }, JsonOptions);
        }
        catch (Exception ex)
        {
            return ToolFailed(activity, ex);
        }
    }

    [Description("Recupera la ficha completa de un experimento por su identificador: materiales, pasos, seguridad, conceptos y fuente.")]
    public async Task<string> GetExperimentDetails(
        [Description("Identificador del experimento, por ejemplo exp-volcanes-001.")] string experimentId,
        CancellationToken cancellationToken = default)
    {
        using var activity = StartTool("get_experiment_details");
        activity?.SetTag("tool.experiment_id", experimentId);
        if (!budget.TryConsume())
        {
            return LimitReached(activity);
        }

        try
        {
            var record = await catalog.GetByIdAsync(experimentId, cancellationToken);
            if (record is null)
            {
                return JsonSerializer.Serialize(new { error = "not_found", message = $"No existe el experimento {experimentId}." }, JsonOptions);
            }

            return JsonSerializer.Serialize(record, JsonOptions);
        }
        catch (Exception ex)
        {
            return ToolFailed(activity, ex);
        }
    }

    private Activity? StartTool(string name)
    {
        var activity = ScienceActivityTelemetry.Source.StartActivity($"tool.{name}");
        activity?.SetTag("tool.name", name);
        activity?.SetTag("tool.budget_limit", budget.Limit);
        return activity;
    }

    private string LimitReached(Activity? activity)
    {
        activity?.SetTag("tool.budget_exhausted", true);
        activity?.SetStatus(ActivityStatusCode.Error, "limit_reached");
        return JsonSerializer.Serialize(new { error = "limit_reached", message = "Se alcanzó el máximo de llamadas a herramientas para esta solicitud." }, JsonOptions);
    }

    private static string ToolFailed(Activity? activity, Exception ex)
    {
        activity?.SetTag("tool.error_type", ex.GetType().Name);
        activity?.RecordException(ex);
        return JsonSerializer.Serialize(new { error = "tool_failed", message = "La herramienta no pudo completar la consulta. No inventes datos." }, JsonOptions);
    }
}
