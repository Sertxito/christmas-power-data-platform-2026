namespace ScienceActivityAgent.Domain.Models;

public sealed record ActivityRequest(
    string Topic,
    int Age,
    int Participants,
    int DurationMinutes,
    string? Constraints);

public sealed record AdaptationRequest(
    int TargetAge,
    int? DurationMinutes,
    string ScientificDepth,
    bool KeepExperiment);

// Lo que propone el agente. Materiales, instrucciones, seguridad y fuentes se
// toman de la ficha recuperada: el modelo no los redacta.
public sealed record ActivityProposal(
    string ExperimentId,
    string Title,
    IReadOnlyList<string> LearningObjectives,
    IReadOnlyList<ScheduleBlock> Schedule,
    PedagogicalAdaptation PedagogicalAdaptation);

public sealed record ScheduleBlock(string Name, int DurationMinutes, string Description, string Objective);

public sealed record PedagogicalAdaptation(
    string Language,
    string ScientificDepth,
    IReadOnlyList<string> Questions,
    IReadOnlyList<string> Dynamics);

public sealed record ActivityPlan(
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
    IReadOnlyList<SourceReference> Sources);

public sealed record PlannedMaterial(string Name, string Quantity, string Unit, string Notes, string SourceReference);

public sealed record SafetyPlan(IReadOnlyList<string> Precautions, string Supervision, IReadOnlyList<string> Restrictions);

public sealed record SourceReference(string Id, string Title, string Url, string Section);
