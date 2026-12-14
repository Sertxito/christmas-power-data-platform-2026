using System.Diagnostics;
using System.Text.Json;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Models;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.Extensions.Logging;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;

namespace ScienceActivityAgent.Infrastructure.Search;

public sealed class ExperimentIndexLoader(
    SearchIndexClient indexClient,
    SearchClient searchClient,
    IEmbeddingService embeddings,
    string indexName,
    ILogger<ExperimentIndexLoader> logger)
{
    public async Task EnsureIndexAsync(CancellationToken cancellationToken)
    {
        var expected = ExperimentIndexSchema.Build(indexName);

        SearchIndex? existing;
        try
        {
            existing = (await indexClient.GetIndexAsync(indexName, cancellationToken)).Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            existing = null;
        }

        if (existing is null)
        {
            await indexClient.CreateIndexAsync(expected, cancellationToken);
            logger.LogInformation("Índice {IndexName} creado.", indexName);
            return;
        }

        var dimensions = existing.Fields.FirstOrDefault(f => f.Name == "contentVector")?.VectorSearchDimensions;
        if (dimensions != ExperimentIndexSchema.Dimensions)
        {
            throw new InvalidOperationException(
                $"El índice {indexName} tiene {dimensions?.ToString() ?? "ningún"} dimensiones en contentVector y el modelo de embeddings produce {ExperimentIndexSchema.Dimensions}. Requiere migración controlada: crear un índice nuevo y recargar el catálogo.");
        }
    }

    public async Task<int> UpsertAsync(IEnumerable<ExperimentRecord> experiments, CancellationToken cancellationToken)
    {
        using var activity = ScienceActivityTelemetry.Source.StartActivity("catalog.index.upsert");
        activity?.SetTag("search.index", indexName);

        var documents = new List<ExperimentIndexDocument>();
        foreach (var experiment in experiments)
        {
            var text = ExperimentIndexMapper.RetrievalText(experiment);
            var vector = await embeddings.EmbedAsync(text, cancellationToken);
            documents.Add(ExperimentIndexMapper.ToDocument(experiment, text, vector));
        }

        if (documents.Count == 0)
        {
            return 0;
        }

        await searchClient.IndexDocumentsAsync(IndexDocumentsBatch.MergeOrUpload(documents), cancellationToken: cancellationToken);
        activity?.SetTag("catalog.documents", documents.Count);
        return documents.Count;
    }
}

public static class ExperimentCatalogFiles
{
    public static async Task<IReadOnlyList<ExperimentRecord>> LoadAsync(string directory, CancellationToken cancellationToken)
    {
        var experiments = new List<ExperimentRecord>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            await using var stream = File.OpenRead(file);
            var record = await JsonSerializer.DeserializeAsync<ExperimentRecord>(stream, CatalogJson.Options, cancellationToken)
                ?? throw new InvalidDataException($"La ficha {Path.GetFileName(file)} está vacía.");

            if (!ReviewStatuses.Contains(record.ReviewStatus))
            {
                throw new InvalidDataException($"La ficha {record.Id} tiene un reviewStatus no válido: {record.ReviewStatus}.");
            }

            experiments.Add(record);
        }

        return experiments;
    }

    private static readonly HashSet<string> ReviewStatuses = [ReviewStatus.Pending, ReviewStatus.Reviewed, ReviewStatus.Rejected];
}
