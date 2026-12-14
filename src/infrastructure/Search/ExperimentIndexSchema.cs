using System.Text.Json;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using ScienceActivityAgent.Domain.Models;

namespace ScienceActivityAgent.Infrastructure.Search;

public static class ExperimentIndexSchema
{
    public const int Dimensions = 1536;
    public const string VectorProfile = "science-hnsw-cosine";
    public const string VectorAlgorithm = "science-hnsw";
    public const string ContentVectorField = "ContentVector";

    public static SearchIndex Build(string indexName)
    {
        var fields = new FieldBuilder().Build(typeof(ExperimentIndexDocument));

        return new SearchIndex(indexName, fields)
        {
            VectorSearch = new VectorSearch
            {
                Algorithms =
                {
                    new HnswAlgorithmConfiguration(VectorAlgorithm)
                    {
                        Parameters = new HnswParameters { Metric = VectorSearchAlgorithmMetric.Cosine, M = 4, EfConstruction = 400, EfSearch = 500 },
                    },
                },
                Profiles = { new VectorSearchProfile(VectorProfile, VectorAlgorithm) },
            },
        };
    }
}

public static class ExperimentIndexMapper
{
    public static ExperimentIndexDocument ToDocument(ExperimentRecord experiment, string retrievalText, float[] vector) => new()
    {
        Id = experiment.Id,
        Title = experiment.Title,
        Description = experiment.Description,
        Category = experiment.Category,
        RetrievalText = retrievalText,
        MinimumAge = experiment.MinimumAge,
        MaximumAge = experiment.MaximumAge,
        EstimatedDurationMinutes = experiment.EstimatedDurationMinutes,
        ReviewStatus = experiment.ReviewStatus,
        SourceId = experiment.SourceId,
        SourceTitle = experiment.SourceTitle,
        SourceUrl = experiment.SourceUrl,
        Payload = JsonSerializer.Serialize(experiment, CatalogJson.Options),
        ContentVector = vector,
    };

    public static string RetrievalText(ExperimentRecord experiment) =>
        string.Join(
            ". ",
            experiment.Title,
            experiment.Description,
            $"Categoría: {experiment.Category}",
            $"Conceptos: {string.Join(", ", experiment.ScientificConcepts)}",
            $"Materiales: {string.Join(", ", experiment.Materials.Select(m => m.Name))}",
            $"Objetivos: {string.Join(" ", experiment.LearningObjectives)}",
            experiment.ScientificExplanation);
}
