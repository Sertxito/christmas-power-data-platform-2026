using System.Diagnostics;
using System.Text.Json;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Models;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Infrastructure.Options;

namespace ScienceActivityAgent.Infrastructure.Search;

public sealed class AzureSearchExperimentCatalog(
    SearchClient searchClient,
    IEmbeddingService embeddings,
    AzureSearchOptions options) : IExperimentCatalog
{
    private const string ContentVectorField = "contentVector";

    public async Task<IReadOnlyList<ExperimentSearchHit>> SearchAsync(ExperimentSearchQuery query, CancellationToken cancellationToken)
    {
        using var activity = ScienceActivityTelemetry.Source.StartActivity("search.experiments.hybrid");
        activity?.SetTag("search.index", options.IndexName);
        activity?.SetTag("search.top", query.MaxResults);
        activity?.SetTag("search.age", query.Age);
        activity?.SetTag("search.semantic_ranker", false);

        var queryText = string.Join(". ", query.Topic, query.Constraints ?? string.Empty).Trim();
        var vector = await embeddings.EmbedAsync(queryText, cancellationToken);

        var searchOptions = new SearchOptions
        {
            Size = query.MaxResults,
            Filter = $"reviewStatus eq 'reviewed' and minimumAge le {query.Age} and maximumAge ge {query.Age}",
            VectorSearch = new VectorSearchOptions
            {
                Queries =
                {
                    new VectorizedQuery(vector)
                    {
                        KNearestNeighborsCount = query.MaxResults,
                        Fields = { ContentVectorField },
                    },
                },
            },
        };
        searchOptions.Select.Add("id");
        searchOptions.Select.Add("title");
        searchOptions.Select.Add("description");
        searchOptions.Select.Add("minimumAge");
        searchOptions.Select.Add("maximumAge");
        searchOptions.Select.Add("estimatedDurationMinutes");
        searchOptions.Select.Add("reviewStatus");
        searchOptions.Select.Add("sourceTitle");

        var response = await searchClient.SearchAsync<ExperimentIndexDocument>(queryText, searchOptions, cancellationToken);

        var hits = new List<ExperimentSearchHit>();
        foreach (var result in response.Value.GetResults())
        {
            var doc = result.Document;
            var warnings = doc.EstimatedDurationMinutes > 0 && query.DurationMinutes != doc.EstimatedDurationMinutes
                ? new[] { $"Duración del experimento aislado: {doc.EstimatedDurationMinutes} min." }
                : Array.Empty<string>();

            hits.Add(new ExperimentSearchHit(
                Id: doc.Id,
                Title: doc.Title,
                Summary: doc.Description,
                MinimumAge: doc.MinimumAge,
                MaximumAge: doc.MaximumAge,
                EstimatedDurationMinutes: doc.EstimatedDurationMinutes,
                Relevance: result.Score ?? 0,
                SourceTitle: doc.SourceTitle,
                ReviewStatus: doc.ReviewStatus,
                Warnings: warnings));
        }

        activity?.SetTag("search.results", hits.Count);
        activity?.SetTag("search.document_ids", string.Join(",", hits.Select(h => h.Id)));
        return hits;
    }

    public async Task<ExperimentRecord?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        using var activity = ScienceActivityTelemetry.Source.StartActivity("search.experiments.get_by_id");
        activity?.SetTag("search.index", options.IndexName);
        activity?.SetTag("search.document_id", id);

        try
        {
            var response = await searchClient.GetDocumentAsync<ExperimentIndexDocument>(id, cancellationToken: cancellationToken);
            var record = JsonSerializer.Deserialize<ExperimentRecord>(response.Value.Payload, CatalogJson.Options);
            activity?.SetTag("search.found", record is not null);
            return record;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            activity?.SetTag("search.found", false);
            return null;
        }
    }
}
