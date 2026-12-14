using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Application.Services;

public static class OperationFailureCodes
{
    public const string ActivityNotFound = "ACTIVITY_NOT_FOUND";
    public const string ExperimentDetailsUnavailable = "EXPERIMENT_DETAILS_UNAVAILABLE";
    public const string NoProposal = "AGENT_NO_PROPOSAL";
}

public sealed record OperationFailure(string Code, string Message);

public sealed record ActivityOutcome(
    string ExecutionId,
    string? TraceId,
    int DurationMs,
    StoredActivity? Activity,
    ActivityPlan? Plan,
    ValidationResult? Validation,
    OperationFailure? Failure);
