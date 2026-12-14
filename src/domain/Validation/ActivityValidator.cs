using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Domain.Validation;

public static class ValidationCodes
{
    public const string ExperimentNotFound = "EXPERIMENT_NOT_FOUND";
    public const string ExperimentNotReviewed = "EXPERIMENT_NOT_REVIEWED";
    public const string ExperimentMismatch = "EXPERIMENT_MISMATCH";
    public const string ExperimentChanged = "EXPERIMENT_CHANGED";
    public const string AgeOutOfRange = "AGE_OUT_OF_RANGE";
    public const string ParticipantsOutOfRange = "PARTICIPANTS_OUT_OF_RANGE";
    public const string DurationOutOfRange = "DURATION_OUT_OF_RANGE";
    public const string ScheduleBlockInvalid = "SCHEDULE_BLOCK_INVALID";
    public const string ScheduleSumMismatch = "SCHEDULE_SUM_MISMATCH";
    public const string MissingField = "MISSING_FIELD";
    public const string MaterialsMissing = "MATERIALS_MISSING";
    public const string SafetyMissing = "SAFETY_MISSING";
    public const string SourceMissing = "SOURCE_MISSING";
    public const string ExperimentDurationDiffers = "EXPERIMENT_DURATION_DIFFERS";
}

public sealed record ValidationIssue(string Code, string Message);

public sealed record ValidationResult(
    IReadOnlyList<string> Warnings,
    IReadOnlyList<ValidationIssue> Errors,
    bool HumanReviewRequired)
{
    public bool IsValid => Errors.Count == 0;

    public string Status => Errors.Count > 0 ? "error" : Warnings.Count > 0 ? "warning" : "ok";
}

public sealed class ActivityValidator
{
    public const int MaxParticipants = 40;
    public const int MinDurationMinutes = 10;
    public const int MaxDurationMinutes = 240;

    public ValidationResult Validate(
        int age,
        int participants,
        int durationMinutes,
        ExperimentRecord? experiment,
        ActivityProposal proposal,
        string? requiredExperimentId = null,
        bool requireQuestions = false)
    {
        var errors = new List<ValidationIssue>();
        var warnings = new List<string>();

        if (experiment is null)
        {
            errors.Add(new(ValidationCodes.ExperimentNotFound, "El experimento indicado no existe en el catálogo."));
            return Build(warnings, errors);
        }

        if (experiment.ReviewStatus != ReviewStatus.Reviewed)
        {
            errors.Add(new(ValidationCodes.ExperimentNotReviewed,
                $"El experimento {experiment.Id} no está revisado (estado: {experiment.ReviewStatus})."));
        }

        if (requiredExperimentId is not null && experiment.Id != requiredExperimentId)
        {
            errors.Add(new(ValidationCodes.ExperimentChanged,
                $"La adaptación debe conservar el experimento {requiredExperimentId}, pero se propuso {experiment.Id}."));
        }

        if (proposal.ExperimentId != experiment.Id)
        {
            errors.Add(new(ValidationCodes.ExperimentMismatch,
                $"La propuesta indica {proposal.ExperimentId} y la ficha recuperada es {experiment.Id}."));
        }

        if (age < experiment.MinimumAge || age > experiment.MaximumAge)
        {
            errors.Add(new(ValidationCodes.AgeOutOfRange,
                $"El experimento {experiment.Id} está definido para edades de {experiment.MinimumAge} a {experiment.MaximumAge} años; se solicitó {age}."));
        }

        if (participants < 1 || participants > MaxParticipants)
        {
            errors.Add(new(ValidationCodes.ParticipantsOutOfRange,
                $"El número de participantes debe estar entre 1 y {MaxParticipants}; se solicitó {participants}."));
        }

        if (durationMinutes < MinDurationMinutes || durationMinutes > MaxDurationMinutes)
        {
            errors.Add(new(ValidationCodes.DurationOutOfRange,
                $"La duración debe estar entre {MinDurationMinutes} y {MaxDurationMinutes} minutos; se solicitó {durationMinutes}."));
        }

        if (durationMinutes != experiment.EstimatedDurationMinutes)
        {
            warnings.Add(
                $"La duración del experimento aislado es {experiment.EstimatedDurationMinutes} min; la actividad completa dura {durationMinutes} min e incluye introducción y cierre.");
        }

        ValidateSchedule(proposal.Schedule, durationMinutes, errors);

        if (proposal.LearningObjectives.Count == 0)
        {
            errors.Add(new(ValidationCodes.MissingField, "Faltan los objetivos de aprendizaje."));
        }

        if (requireQuestions && proposal.PedagogicalAdaptation.Questions.Count == 0)
        {
            errors.Add(new(ValidationCodes.MissingField, "La adaptación debe incluir preguntas para el razonamiento."));
        }

        if (experiment.Materials.Count == 0)
        {
            errors.Add(new(ValidationCodes.MaterialsMissing, $"El experimento {experiment.Id} no tiene materiales registrados."));
        }

        if (experiment.SafetyRecommendations.Count == 0)
        {
            errors.Add(new(ValidationCodes.SafetyMissing, $"El experimento {experiment.Id} no tiene recomendaciones de seguridad."));
        }

        if (string.IsNullOrWhiteSpace(experiment.SourceId) || !Uri.TryCreate(experiment.SourceUrl, UriKind.Absolute, out _))
        {
            errors.Add(new(ValidationCodes.SourceMissing, $"El experimento {experiment.Id} no tiene una fuente verificable."));
        }

        return Build(warnings, errors);
    }

    private static void ValidateSchedule(IReadOnlyList<ScheduleBlock> schedule, int durationMinutes, List<ValidationIssue> errors)
    {
        if (schedule.Count == 0)
        {
            errors.Add(new(ValidationCodes.ScheduleSumMismatch, $"La planificación no tiene bloques; debe sumar {durationMinutes} minutos."));
            return;
        }

        foreach (var block in schedule.Where(b => b.DurationMinutes <= 0))
        {
            errors.Add(new(ValidationCodes.ScheduleBlockInvalid, $"El bloque «{block.Name}» tiene una duración no válida ({block.DurationMinutes} min)."));
        }

        var total = schedule.Sum(b => b.DurationMinutes);
        if (total != durationMinutes)
        {
            errors.Add(new(ValidationCodes.ScheduleSumMismatch,
                $"La planificación suma {total} minutos y debe sumar exactamente {durationMinutes}."));
        }
    }

    private static ValidationResult Build(List<string> warnings, List<ValidationIssue> errors) =>
        new(warnings, errors, HumanReviewRequired: true);
}
