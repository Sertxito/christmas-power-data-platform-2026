using ScienceActivityAgent.Application.Services;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Api.Contracts;

public sealed record CreateActivityRequest(
    string Topic,
    int Age,
    int Participants,
    int DurationMinutes,
    string? Constraints);

public sealed record AdaptActivityRequest(
    int TargetAge,
    int? DurationMinutes,
    string ScientificDepth,
    bool KeepExperiment = true);

public sealed record ActivityResponse(
    string ActivityId,
    string Title,
    string Topic,
    int Age,
    int Participants,
    int DurationMinutes,
    string ExperimentId,
    IReadOnlyList<string> LearningObjectives,
    IReadOnlyList<PlannedMaterial> Materials,
    IReadOnlyList<string> Instructions,
    IReadOnlyList<ScheduleBlock> Schedule,
    PedagogicalAdaptation PedagogicalAdaptation,
    SafetyPlan Safety,
    IReadOnlyList<SourceReference> Sources,
    ValidationResponse Validation,
    string? ExecutionId,
    string? TraceId,
    int DurationMs,
    string Status);

public sealed record ValidationResponse(
    string Status,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<ValidationIssue> Errors,
    bool HumanReviewRequired);

public static class ActivityResponseMapper
{
    public static ActivityResponse From(ActivityPlan plan, ValidationResult validation, string executionId, string? traceId, int durationMs) => new(
        ActivityId: plan.ActivityId,
        Title: plan.Title,
        Topic: plan.Topic,
        Age: plan.Age,
        Participants: plan.Participants,
        DurationMinutes: plan.DurationMinutes,
        ExperimentId: plan.ExperimentId,
        LearningObjectives: plan.LearningObjectives,
        Materials: plan.Materials,
        Instructions: plan.Instructions,
        Schedule: plan.Schedule,
        PedagogicalAdaptation: plan.PedagogicalAdaptation,
        Safety: plan.Safety,
        Sources: plan.Sources,
        Validation: new ValidationResponse(validation.Status, validation.Warnings, validation.Errors, validation.HumanReviewRequired),
        ExecutionId: executionId,
        TraceId: traceId,
        DurationMs: durationMs,
        Status: "completed");
}
