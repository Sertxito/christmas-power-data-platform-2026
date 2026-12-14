namespace ScienceActivityAgent.Domain.Models;

public static class ReviewStatus
{
    public const string Pending = "pending";
    public const string Reviewed = "reviewed";
    public const string Rejected = "rejected";
}

public sealed record ExperimentRecord(
    string Id,
    string Title,
    string Description,
    string Category,
    IReadOnlyList<string> ScientificConcepts,
    int MinimumAge,
    int MaximumAge,
    int EstimatedDurationMinutes,
    IReadOnlyList<MaterialItem> Materials,
    IReadOnlyList<string> Instructions,
    IReadOnlyList<string> SafetyRecommendations,
    string Supervision,
    IReadOnlyList<string> LearningObjectives,
    string ScientificExplanation,
    IReadOnlyDictionary<string, string> AdaptationsByAge,
    string ParticipantLimitations,
    string SourceId,
    string SourceTitle,
    string SourceUrl,
    string SourceType,
    string ReviewStatus,
    string? ReviewedBy,
    string? ReviewedAt,
    ProvenanceInfo Provenance);

public sealed record MaterialItem(string Name, string Quantity, string Unit, string Notes);

public sealed record ProvenanceInfo(IReadOnlyList<string> OriginalFields, IReadOnlyList<string> GeneratedFields);
