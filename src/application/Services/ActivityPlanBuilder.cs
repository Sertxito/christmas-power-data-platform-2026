using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Application.Services;

public static class ActivityPlanBuilder
{
    public const string DemoNotice = "Demo técnica: no realizar en casa ni sin supervisión. El experimento no está validado didácticamente para uso real.";

    public static ActivityPlan Build(
        string activityId,
        ExperimentRecord experiment,
        ActivityProposal proposal,
        string topic,
        int age,
        int participants,
        int durationMinutes)
    {
        var source = new SourceReference(experiment.SourceId, experiment.SourceTitle, experiment.SourceUrl, "Ficha del catálogo");

        return new ActivityPlan(
            ActivityId: activityId,
            Title: string.IsNullOrWhiteSpace(proposal.Title) ? experiment.Title : proposal.Title,
            Topic: topic,
            Age: age,
            Participants: participants,
            DurationMinutes: durationMinutes,
            ExperimentId: experiment.Id,
            LearningObjectives: proposal.LearningObjectives.Count > 0 ? proposal.LearningObjectives : experiment.LearningObjectives,
            Materials: experiment.Materials
                .Select(m => new PlannedMaterial(m.Name, m.Quantity, m.Unit, m.Notes, experiment.SourceId))
                .ToList(),
            Instructions: experiment.Instructions,
            Schedule: proposal.Schedule,
            PedagogicalAdaptation: proposal.PedagogicalAdaptation,
            Safety: new SafetyPlan(
                [DemoNotice, .. experiment.SafetyRecommendations],
                experiment.Supervision,
                [experiment.ParticipantLimitations]),
            Sources: [source]);
    }
}
