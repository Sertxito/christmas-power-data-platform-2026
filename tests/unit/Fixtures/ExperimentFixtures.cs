using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Tests.Unit.Fixtures;

public static class ExperimentFixtures
{
    public const string VolcanoId = "exp-volcanes-001";

    public static ExperimentRecord Volcano(string reviewStatus = ReviewStatus.Reviewed) => new(
        Id: VolcanoId,
        Title: "Erupción de un volcán modelo",
        Description: "Reacción ácido-base que simula una erupción.",
        Category: "Ciencias de la Tierra",
        ScientificConcepts: ["reacción ácido-base", "gases"],
        MinimumAge: 6,
        MaximumAge: 14,
        EstimatedDurationMinutes: 45,
        Materials: [new MaterialItem("Bicarbonato de sodio", "3", "cucharadas", "Polvo blanco")],
        Instructions: ["Coloca el bicarbonato en el recipiente.", "Añade el vinagre."],
        SafetyRecommendations: ["Gafas de protección.", "No ingerir."],
        Supervision: "Adulto responsable durante toda la actividad.",
        LearningObjectives: ["Relacionar gases con reacciones químicas."],
        ScientificExplanation: "El bicarbonato reacciona con el ácido acético y libera dióxido de carbono.",
        AdaptationsByAge: new Dictionary<string, string> { ["14"] = "Añadir cálculo de cantidades." },
        ParticipantLimitations: "Vigilar alergias a los materiales.",
        SourceId: "src-usgs-volcanes",
        SourceTitle: "USGS Volcano Hazards Program",
        SourceUrl: "https://www.usgs.gov/programs/VHP",
        SourceType: "institucional",
        ReviewStatus: reviewStatus,
        ReviewedBy: null,
        ReviewedAt: null,
        Provenance: new ProvenanceInfo(["materials", "instructions", "safetyRecommendations"], ["learningObjectives"]));

    public static ActivityProposal Proposal(
        string experimentId = VolcanoId,
        params int[] blockMinutes) => new(
        ExperimentId: experimentId,
        Title: "Taller de volcanes",
        LearningObjectives: ["Explicar qué produce una erupción."],
        Schedule: blockMinutes.Select((m, i) => new ScheduleBlock($"Bloque {i + 1}", m, "Descripción", "Objetivo")).ToList(),
        PedagogicalAdaptation: new PedagogicalAdaptation("sencillo", "basic", ["¿Qué gas aparece?"], ["Predicción en grupo"]));
}
