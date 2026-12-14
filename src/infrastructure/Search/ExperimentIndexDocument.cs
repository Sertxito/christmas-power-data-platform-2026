using System.Text.Json.Serialization;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;

namespace ScienceActivityAgent.Infrastructure.Search;

public sealed class ExperimentIndexDocument
{
    [SimpleField(IsKey = true, IsFilterable = true)]
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsLucene)]
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsLucene)]
    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [SimpleField(IsFilterable = true, IsFacetable = true)]
    [JsonPropertyName("category")]
    public string Category { get; set; } = "";

    [SearchableField(AnalyzerName = LexicalAnalyzerName.Values.EsLucene)]
    [JsonPropertyName("retrievalText")]
    public string RetrievalText { get; set; } = "";

    [SimpleField(IsFilterable = true)]
    [JsonPropertyName("minimumAge")]
    public int MinimumAge { get; set; }

    [SimpleField(IsFilterable = true)]
    [JsonPropertyName("maximumAge")]
    public int MaximumAge { get; set; }

    [SimpleField]
    [JsonPropertyName("estimatedDurationMinutes")]
    public int EstimatedDurationMinutes { get; set; }

    [SimpleField(IsFilterable = true)]
    [JsonPropertyName("reviewStatus")]
    public string ReviewStatus { get; set; } = "";

    [SimpleField]
    [JsonPropertyName("sourceId")]
    public string SourceId { get; set; } = "";

    [SimpleField]
    [JsonPropertyName("sourceTitle")]
    public string SourceTitle { get; set; } = "";

    [SimpleField]
    [JsonPropertyName("sourceUrl")]
    public string SourceUrl { get; set; } = "";

    // Ficha completa en JSON: se recupera por ID sin reconstruirla desde campos sueltos.
    [SimpleField(IsFilterable = false, IsSortable = false, IsFacetable = false)]
    [JsonPropertyName("payload")]
    public string Payload { get; set; } = "";

    [VectorSearchField(VectorSearchDimensions = ExperimentIndexSchema.Dimensions, VectorSearchProfileName = ExperimentIndexSchema.VectorProfile)]
    [JsonPropertyName("contentVector")]
    public IReadOnlyList<float>? ContentVector { get; set; }
}
