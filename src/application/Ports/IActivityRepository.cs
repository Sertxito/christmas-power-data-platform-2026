using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Application.Ports;

public interface IActivityRepository
{
    Task SaveAsync(StoredActivity activity, CancellationToken cancellationToken);

    Task<StoredActivity?> GetAsync(string activityId, CancellationToken cancellationToken);
}

public sealed record StoredActivity(
    string ActivityId,
    string? ParentActivityId,
    int Version,
    string Operation,
    string Topic,
    int Age,
    int Participants,
    int DurationMinutes,
    string? Constraints,
    string ScientificDepth,
    string ExperimentId,
    ActivityPlan Plan,
    string ExecutionId,
    string? TraceId,
    int DurationMs,
    string Status,
    DateTimeOffset CreatedAtUtc,
    ValidationResult Validation);
