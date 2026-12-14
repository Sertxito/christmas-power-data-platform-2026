using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Application.Ports;

public interface IActivityAgent
{
    Task<ActivityProposal?> ProposeAsync(AgentTask task, CancellationToken cancellationToken);
}

public sealed record AgentTask(
    string Instruction,
    string? CorrectionFeedback,
    ActivityProposal? PreviousProposal,
    string? RequiredExperimentId,
    ToolBudget Budget);

public sealed class ToolBudget(int limit = ToolBudget.DefaultLimit)
{
    public const int DefaultLimit = 6;

    private int used;

    public int Limit { get; } = limit;

    public int Used => Volatile.Read(ref used);

    public bool TryConsume() => Interlocked.Increment(ref used) <= Limit;
}
