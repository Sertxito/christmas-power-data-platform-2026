using System.Diagnostics;
using System.ClientModel;
using Azure;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using ScienceActivityAgent.Api.Contracts;
using ScienceActivityAgent.Api.Services;
using ScienceActivityAgent.Application.Services;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Api.Endpoints;

public static class ActivityEndpoints
{
    private static readonly string[] ScientificDepths = ["basic", "intermediate", "advanced"];

    public static RouteGroupBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/activities").WithTags("Activities");

        group.MapPost("", GenerateAsync).WithName("GenerateActivity").WithSummary("Genera una actividad a partir del catálogo revisado.");
        group.MapPost("/{activityId}/adapt", AdaptAsync).WithName("AdaptActivity").WithSummary("Adapta una actividad persistida. Mantiene el experimento si keepExperiment es true.");
        group.MapGet("/{activityId}", GetAsync).WithName("GetActivity").WithSummary("Consulta una actividad persistida.");

        return group;
    }

    private static async Task<IResult> GenerateAsync(
        CreateActivityRequest request,
        ActivityService service,
        ExecutionGate gate,
        IOptions<AgentTimeoutOptions> timeout,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var inputError = ValidateCreate(request);
        if (inputError is not null)
        {
            return inputError;
        }

        return await RunExclusiveAsync(gate, timeout.Value, loggerFactory, cancellationToken, token =>
            service.GenerateAsync(new ActivityRequest(request.Topic.Trim(), request.Age, request.Participants, request.DurationMinutes, request.Constraints?.Trim()), token));
    }

    private static async Task<IResult> AdaptAsync(
        string activityId,
        AdaptActivityRequest request,
        ActivityService service,
        ExecutionGate gate,
        IOptions<AgentTimeoutOptions> timeout,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var inputError = ValidateAdapt(request);
        if (inputError is not null)
        {
            return inputError;
        }

        return await RunExclusiveAsync(gate, timeout.Value, loggerFactory, cancellationToken, token =>
            service.AdaptAsync(activityId, new AdaptationRequest(request.TargetAge, request.DurationMinutes, request.ScientificDepth, request.KeepExperiment), token));
    }

    private static async Task<IResult> GetAsync(string activityId, ActivityService service, CancellationToken cancellationToken)
    {
        var stored = await service.GetStoredAsync(activityId, cancellationToken);
        if (stored is null)
        {
            return Problem(StatusCodes.Status404NotFound, "Actividad no encontrada", $"No existe la actividad {activityId}.");
        }

        return TypedResults.Ok(ActivityResponseMapper.From(stored.Plan, stored.Validation, stored.ExecutionId, stored.TraceId, stored.DurationMs));
    }

    private static async Task<IResult> RunExclusiveAsync(
        ExecutionGate gate,
        AgentTimeoutOptions timeout,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken,
        Func<CancellationToken, Task<ActivityOutcome>> operation)
    {
        var logger = loggerFactory.CreateLogger("ScienceActivityAgent.Api.Activities");
        if (!gate.TryEnter())
        {
            return Problem(StatusCodes.Status409Conflict, "Ejecución en curso", "Ya hay una actividad generándose. Espera a que termine.");
        }

        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linked.CancelAfter(TimeSpan.FromSeconds(timeout.TimeoutSeconds));

            var outcome = await operation(linked.Token);
            return ToResult(outcome);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Problem(StatusCodes.Status504GatewayTimeout, "Tiempo agotado", $"La ejecución superó {timeout.TimeoutSeconds} segundos.", traceId: CurrentTraceId());
        }
        catch (Exception ex) when (ex is RequestFailedException or ClientResultException)
        {
            logger.LogError(ex, "Fallo de dependencia externa durante la ejecución.");
            return Problem(StatusCodes.Status502BadGateway, "Dependencia externa no disponible", "Azure AI Search o Azure OpenAI devolvieron un error. Revisa el Trace ID en Aspire Dashboard.", traceId: CurrentTraceId());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error no controlado durante la ejecución del agente.");
            return Problem(StatusCodes.Status502BadGateway, "Error durante la ejecución", "La ejecución falló antes de completarse. Revisa el Trace ID en Aspire Dashboard.", traceId: CurrentTraceId());
        }
        finally
        {
            gate.Exit();
        }
    }

    private static IResult ToResult(ActivityOutcome outcome)
    {
        if (outcome.Failure is not null)
        {
            var status = outcome.Failure.Code == OperationFailureCodes.ActivityNotFound
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status502BadGateway;
            var title = status == StatusCodes.Status404NotFound ? "Actividad no encontrada" : "Error del agente o del catálogo";

            return Problem(status, title, outcome.Failure.Message, outcome, outcome.Failure.Code);
        }

        if (outcome.Validation is null)
        {
            return Problem(StatusCodes.Status500InternalServerError, "Resultado incompleto", "La ejecución terminó sin validación.", outcome);
        }

        if (!outcome.Validation.IsValid)
        {
            return Problem(
                StatusCodes.Status422UnprocessableEntity,
                "La propuesta no supera la validación",
                string.Join(" ", outcome.Validation.Errors.Select(e => e.Message)),
                outcome,
                errors: outcome.Validation.Errors,
                warnings: outcome.Validation.Warnings);
        }

        if (outcome.Plan is null)
        {
            return Problem(StatusCodes.Status500InternalServerError, "Resultado incompleto", "La ejecución terminó sin plan.", outcome);
        }

        return TypedResults.Ok(ActivityResponseMapper.From(outcome.Plan, outcome.Validation, outcome.ExecutionId, outcome.TraceId, outcome.DurationMs));
    }

    private static IResult? ValidateCreate(CreateActivityRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Topic) || request.Topic.Length > 200)
        {
            return Problem(StatusCodes.Status400BadRequest, "Tema no válido", "El tema es obligatorio y tiene como máximo 200 caracteres.");
        }

        if (request.Age is < 3 or > 18)
        {
            return Problem(StatusCodes.Status400BadRequest, "Edad no válida", "La edad debe estar entre 3 y 18 años.");
        }

        if (request.Participants is < 1 or > ActivityValidator.MaxParticipants)
        {
            return Problem(StatusCodes.Status400BadRequest, "Participantes no válidos", $"Entre 1 y {ActivityValidator.MaxParticipants} participantes.");
        }

        if (request.DurationMinutes is < ActivityValidator.MinDurationMinutes or > ActivityValidator.MaxDurationMinutes)
        {
            return Problem(StatusCodes.Status400BadRequest, "Duración no válida", $"La duración debe estar entre {ActivityValidator.MinDurationMinutes} y {ActivityValidator.MaxDurationMinutes} minutos.");
        }

        return null;
    }

    private static IResult? ValidateAdapt(AdaptActivityRequest request)
    {
        if (request.TargetAge is < 3 or > 18)
        {
            return Problem(StatusCodes.Status400BadRequest, "Edad no válida", "La edad objetivo debe estar entre 3 y 18 años.");
        }

        if (request.DurationMinutes is not null && request.DurationMinutes is < ActivityValidator.MinDurationMinutes or > ActivityValidator.MaxDurationMinutes)
        {
            return Problem(StatusCodes.Status400BadRequest, "Duración no válida", $"La duración debe estar entre {ActivityValidator.MinDurationMinutes} y {ActivityValidator.MaxDurationMinutes} minutos.");
        }

        if (!ScientificDepths.Contains(request.ScientificDepth))
        {
            return Problem(StatusCodes.Status400BadRequest, "Profundidad no válida", "La profundidad científica debe ser basic, intermediate o advanced.");
        }

        return null;
    }

    private static string? CurrentTraceId() => Activity.Current?.TraceId.ToString();

    private static IResult Problem(
        int status,
        string title,
        string detail,
        ActivityOutcome? outcome = null,
        string? code = null,
        IReadOnlyList<ValidationIssue>? errors = null,
        IReadOnlyList<string>? warnings = null,
        string? traceId = null)
    {
        var extensions = new Dictionary<string, object?>
        {
            ["traceId"] = traceId ?? outcome?.TraceId ?? CurrentTraceId(),
            ["executionId"] = outcome?.ExecutionId,
            ["code"] = code,
            ["errors"] = errors,
            ["warnings"] = warnings,
        };

        return TypedResults.Problem(title: title, detail: detail, statusCode: status, extensions: extensions);
    }
}
