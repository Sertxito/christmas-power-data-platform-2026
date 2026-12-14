using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;
using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Agent;

public sealed class ActivityAgent : IActivityAgent
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AIAgent agent;
    private readonly IExperimentCatalog catalog;
    private readonly ILogger<ActivityAgent> logger;

    public ActivityAgent(IChatClient chatClient, IExperimentCatalog catalog, ILoggerFactory loggerFactory)
    {
        this.catalog = catalog;
        logger = loggerFactory.CreateLogger<ActivityAgent>();

        var options = new ChatClientAgentOptions
        {
            Name = "science-activity-agent",
            Description = "Diseña actividades científicas a partir del catálogo revisado.",
            ChatOptions = new ChatOptions
            {
                Instructions = AgentPrompts.System,
                ResponseFormat = ChatResponseFormat.ForJsonSchema<ActivityProposal>(JsonOptions),
            },
        };

        agent = chatClient.AsAIAgent(options, loggerFactory)
            .AsBuilder()
            .UseOpenTelemetry(ScienceActivityTelemetry.SourceName, o => o.EnableSensitiveData = false)
            .Build();
    }

    public async Task<ActivityProposal?> ProposeAsync(AgentTask task, CancellationToken cancellationToken)
    {
        using var activity = ScienceActivityTelemetry.Source.StartActivity("agent.propose");
        activity?.SetTag("agent.correction", task.CorrectionFeedback is not null);
        activity?.SetTag("agent.required_experiment_id", task.RequiredExperimentId);

        var tools = new ActivityTools(catalog, task.Budget);
        var runOptions = new ChatClientAgentRunOptions(new ChatOptions { Tools = tools.Create() });
        var session = await agent.CreateSessionAsync(cancellationToken);
        var message = new ChatMessage(ChatRole.User, BuildPrompt(task));

        var response = await agent.RunAsync([message], session, runOptions, cancellationToken);
        activity?.SetTag("agent.tool_calls", task.Budget.Used);

        try
        {
            return JsonSerializer.Deserialize<ActivityProposal>(response.Text, JsonOptions);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "La respuesta del agente no cumple el esquema de propuesta.");
            activity?.SetStatus(System.Diagnostics.ActivityStatusCode.Error, "invalid_schema");
            return null;
        }
    }

    private static string BuildPrompt(AgentTask task)
    {
        var lines = new List<string> { task.Instruction };

        if (task.RequiredExperimentId is not null)
        {
            lines.Add($"Experimento obligatorio: {task.RequiredExperimentId}.");
        }

        if (task.CorrectionFeedback is not null)
        {
            lines.Add("La propuesta anterior no superó la validación. Corrígela con estos errores:");
            lines.Add(task.CorrectionFeedback);
            lines.Add($"Propuesta anterior: {JsonSerializer.Serialize(task.PreviousProposal, JsonOptions)}");
        }

        return string.Join(Environment.NewLine, lines);
    }
}

public static class AgentServiceCollectionExtensions
{
    public static IServiceCollection AddActivityAgent(this IServiceCollection services)
    {
        services.AddSingleton<IActivityAgent, ActivityAgent>();
        return services;
    }
}
