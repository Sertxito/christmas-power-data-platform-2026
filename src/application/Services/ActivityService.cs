using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Application.Services;

public sealed class ActivityService(
    IActivityAgent agent,
    IExperimentCatalog catalog,
    IActivityRepository repository,
    ActivityValidator validator,
    ILogger<ActivityService> logger)
{
    public const int MaxCorrectionAttempts = 1;

    public async Task<ActivityOutcome> GenerateAsync(ActivityRequest request, CancellationToken cancellationToken)
    {
        var executionId = Guid.NewGuid().ToString("N");
        var stopwatch = Stopwatch.StartNew();
        using var activity = StartOperation("generate", executionId);

        var parameters = new ActivityParameters(request.Age, request.Participants, request.DurationMinutes, null, false);
        var check = await ProposeAndValidateAsync(ActivityInstructions.ForGeneration(request), parameters, new ToolBudget(), cancellationToken);

        if (check.Failure is not null || !check.Validation!.IsValid)
        {
            return Rejected(executionId, stopwatch, check, activity);
        }

        var activityId = Guid.NewGuid().ToString("N");
        var plan = ActivityPlanBuilder.Build(activityId, check.Experiment!, check.Proposal!, request.Topic, request.Age, request.Participants, request.DurationMinutes);
        var stored = new StoredActivity(
            ActivityId: activityId,
            ParentActivityId: null,
            Version: 1,
            Operation: "generate",
            Topic: request.Topic,
            Age: request.Age,
            Participants: request.Participants,
            DurationMinutes: request.DurationMinutes,
            Constraints: request.Constraints,
            ScientificDepth: "basic",
            ExperimentId: check.Experiment!.Id,
            Plan: plan,
            ExecutionId: executionId,
            TraceId: activity?.TraceId.ToString(),
            DurationMs: (int)stopwatch.ElapsedMilliseconds,
            Status: "completed",
            CreatedAtUtc: DateTimeOffset.UtcNow,
            Validation: check.Validation!);

        return await CompleteAsync(stored, check.Validation, cancellationToken);
    }

    public async Task<ActivityOutcome> AdaptAsync(string activityId, AdaptationRequest request, CancellationToken cancellationToken)
    {
        var executionId = Guid.NewGuid().ToString("N");
        var stopwatch = Stopwatch.StartNew();
        using var activity = StartOperation("adapt", executionId);

        var parent = await repository.GetAsync(activityId, cancellationToken);
        if (parent is null)
        {
            return Failed(executionId, stopwatch, new OperationFailure(OperationFailureCodes.ActivityNotFound, $"No existe la actividad {activityId}."), activity);
        }

        var duration = request.DurationMinutes ?? parent.DurationMinutes;
        var requiredExperimentId = request.KeepExperiment ? parent.ExperimentId : null;
        var parameters = new ActivityParameters(request.TargetAge, parent.Participants, duration, requiredExperimentId, true);
        var check = await ProposeAndValidateAsync(ActivityInstructions.ForAdaptation(parent, request, duration), parameters, new ToolBudget(), cancellationToken);

        if (check.Failure is not null || !check.Validation!.IsValid)
        {
            return Rejected(executionId, stopwatch, check, activity);
        }

        var newActivityId = Guid.NewGuid().ToString("N");
        var plan = ActivityPlanBuilder.Build(newActivityId, check.Experiment!, check.Proposal!, parent.Topic, request.TargetAge, parent.Participants, duration);
        var stored = new StoredActivity(
            ActivityId: newActivityId,
            ParentActivityId: parent.ActivityId,
            Version: parent.Version + 1,
            Operation: "adapt",
            Topic: parent.Topic,
            Age: request.TargetAge,
            Participants: parent.Participants,
            DurationMinutes: duration,
            Constraints: parent.Constraints,
            ScientificDepth: request.ScientificDepth,
            ExperimentId: check.Experiment!.Id,
            Plan: plan,
            ExecutionId: executionId,
            TraceId: activity?.TraceId.ToString(),
            DurationMs: (int)stopwatch.ElapsedMilliseconds,
            Status: "completed",
            CreatedAtUtc: DateTimeOffset.UtcNow,
            Validation: check.Validation!);

        return await CompleteAsync(stored, check.Validation, cancellationToken);
    }

    public Task<StoredActivity?> GetStoredAsync(string activityId, CancellationToken cancellationToken) =>
        repository.GetAsync(activityId, cancellationToken);

    private static Activity? StartOperation(string operation, string executionId)
    {
        var activity = ScienceActivityTelemetry.Source.StartActivity($"activity.{operation}");
        activity?.SetTag("activity.execution_id", executionId);
        activity?.SetTag("activity.operation", operation);
        return activity;
    }

    private async Task<ProposalCheck> ProposeAndValidateAsync(string instruction, ActivityParameters parameters, ToolBudget budget, CancellationToken cancellationToken)
    {
        var proposal = await agent.ProposeAsync(new AgentTask(instruction, null, null, parameters.RequiredExperimentId, budget), cancellationToken);
        if (proposal is null)
        {
            return ProposalCheck.Fail(new OperationFailure(OperationFailureCodes.NoProposal, "El agente no devolvió una propuesta válida."));
        }

        var check = await ValidateAsync(proposal, parameters, cancellationToken);
        for (var attempt = 0; attempt < MaxCorrectionAttempts && check.Failure is null && !check.Validation!.IsValid; attempt++)
        {
            var feedback = string.Join(" ", check.Validation.Errors.Select(e => e.Message));
            logger.LogInformation("Reintento de corrección del agente con {ErrorCount} errores de validación.", check.Validation.Errors.Count);

            proposal = await agent.ProposeAsync(new AgentTask(instruction, feedback, proposal, parameters.RequiredExperimentId, budget), cancellationToken);
            if (proposal is null)
            {
                return ProposalCheck.Fail(new OperationFailure(OperationFailureCodes.NoProposal, "El agente no devolvió una propuesta válida tras la corrección."));
            }

            check = await ValidateAsync(proposal, parameters, cancellationToken);
        }

        return check;
    }

    private async Task<ProposalCheck> ValidateAsync(ActivityProposal proposal, ActivityParameters parameters, CancellationToken cancellationToken)
    {
        ExperimentRecord? experiment;
        try
        {
            experiment = await catalog.GetByIdAsync(proposal.ExperimentId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "No se pudo recuperar la ficha {ExperimentId}.", proposal.ExperimentId);
            return ProposalCheck.Fail(new OperationFailure(OperationFailureCodes.ExperimentDetailsUnavailable, "No se pudo recuperar la ficha del experimento."));
        }

        var validation = validator.Validate(
            parameters.Age,
            parameters.Participants,
            parameters.DurationMinutes,
            experiment,
            proposal,
            parameters.RequiredExperimentId,
            parameters.RequireQuestions);

        return new ProposalCheck(proposal, experiment, validation, null);
    }

    private async Task<ActivityOutcome> CompleteAsync(StoredActivity stored, ValidationResult validation, CancellationToken cancellationToken)
    {
        await repository.SaveAsync(stored, cancellationToken);
        Activity.Current?.SetTag("activity.id", stored.ActivityId);
        Activity.Current?.SetTag("activity.experiment_id", stored.ExperimentId);
        return new ActivityOutcome(stored.ExecutionId, stored.TraceId, stored.DurationMs, stored, stored.Plan, validation, null);
    }

    private static ActivityOutcome Rejected(string executionId, Stopwatch stopwatch, ProposalCheck check, Activity? activity)
    {
        if (check.Failure is not null)
        {
            return Failed(executionId, stopwatch, check.Failure, activity);
        }

        activity?.SetStatus(ActivityStatusCode.Error, "Validación no superada");
        return new ActivityOutcome(executionId, activity?.TraceId.ToString(), (int)stopwatch.ElapsedMilliseconds, null, null, check.Validation, null);
    }

    private static ActivityOutcome Failed(string executionId, Stopwatch stopwatch, OperationFailure failure, Activity? activity)
    {
        activity?.SetStatus(ActivityStatusCode.Error, failure.Code);
        return new ActivityOutcome(executionId, activity?.TraceId.ToString(), (int)stopwatch.ElapsedMilliseconds, null, null, null, failure);
    }

    private sealed record ActivityParameters(
        int Age,
        int Participants,
        int DurationMinutes,
        string? RequiredExperimentId,
        bool RequireQuestions);

    private sealed record ProposalCheck(
        ActivityProposal? Proposal,
        ExperimentRecord? Experiment,
        ValidationResult? Validation,
        OperationFailure? Failure)
    {
        public static ProposalCheck Fail(OperationFailure failure) => new(null, null, null, failure);
    }
}
