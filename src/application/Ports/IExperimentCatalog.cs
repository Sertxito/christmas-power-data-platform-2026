using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Application.Ports;

public interface IExperimentCatalog
{
    Task<IReadOnlyList<ExperimentSearchHit>> SearchAsync(ExperimentSearchQuery query, CancellationToken cancellationToken);

    Task<ExperimentRecord?> GetByIdAsync(string id, CancellationToken cancellationToken);
}

public sealed record ExperimentSearchQuery(string Topic, int Age, int Participants, int DurationMinutes, string? Constraints, int MaxResults);

public sealed record ExperimentSearchHit(
    string Id,
    string Title,
    string Summary,
    int MinimumAge,
    int MaximumAge,
    int EstimatedDurationMinutes,
    double Relevance,
    string SourceTitle,
    string ReviewStatus,
    IReadOnlyList<string> Warnings);
