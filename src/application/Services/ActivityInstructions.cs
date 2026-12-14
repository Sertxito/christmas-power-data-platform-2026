using ScienceActivityAgent.Application.Ports;
using System.Globalization;
using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Application.Services;

public static class ActivityInstructions
{
    public static string ForGeneration(ActivityRequest request) =>
        string.Create(CultureInfo.InvariantCulture, $"""
            Prepara una actividad científica sobre «{request.Topic}» para {request.Participants} participantes de {request.Age} años,
            con una duración total de {request.DurationMinutes} minutos.
            {(string.IsNullOrWhiteSpace(request.Constraints) ? "" : $"Restricciones indicadas por el usuario: {request.Constraints}.")}
            Busca experimentos revisados en el catálogo, elige uno válido para la edad y explica por qué lo eliges.
            Devuelve la propuesta con el identificador exacto del experimento, un título, objetivos de aprendizaje,
            una planificación cuyos bloques sumen exactamente {request.DurationMinutes} minutos, y la adaptación pedagógica.
            """);

    public static string ForAdaptation(StoredActivity parent, AdaptationRequest request, int durationMinutes)
    {
        var keep = request.KeepExperiment
            ? $"Mantén obligatoriamente el experimento {parent.ExperimentId} y no lo cambies."
            : "Puedes proponer un experimento distinto del catálogo si el original no encaja.";

        return string.Create(CultureInfo.InvariantCulture, $"""
            Adapta la actividad «{parent.Plan.Title}» (experimento {parent.ExperimentId}) para participantes de {request.TargetAge} años,
            con una duración total de {durationMinutes} minutos y profundidad científica «{request.ScientificDepth}».
            {keep}
            Aumenta la profundidad científica de las explicaciones y añade preguntas que fomenten el razonamiento.
            La planificación debe sumar exactamente {durationMinutes} minutos.
            """);
    }
}
