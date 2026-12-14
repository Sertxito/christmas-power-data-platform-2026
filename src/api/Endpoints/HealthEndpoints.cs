using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Microsoft.Extensions.Options;
using ScienceActivityAgent.Infrastructure.Options;
using ScienceActivityAgent.Infrastructure.Persistence;
using ScienceActivityAgent.Observability;

namespace ScienceActivityAgent.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/health").WithTags("Health");

        group.MapGet("", () => Results.Ok(new { status = "ok", service = ObservabilityExtensions.ServiceName, utcNow = DateTimeOffset.UtcNow }))
            .WithName("GetHealth");

        group.MapGet("/dependencies", DependenciesAsync).WithName("GetDependencies");

        return app;
    }

    // No devuelve endpoints ni secretos: solo estado por dependencia.
    private static async Task<IResult> DependenciesAsync(
        SearchIndexClient indexClient,
        SearchClient searchClient,
        ActivityDbContext db,
        IOptions<AzureSearchOptions> search,
        IOptions<AzureOpenAiOptions> openAi,
        CancellationToken cancellationToken)
    {
        var index = await CheckAsync(async () =>
        {
            var definition = (await indexClient.GetIndexAsync(search.Value.IndexName, cancellationToken)).Value;
            var documents = await searchClient.GetDocumentCountAsync(cancellationToken);
            return new { status = "ok", index = search.Value.IndexName, fields = definition.Fields.Count, documents = documents.Value };
        });

        var sqlite = await CheckAsync(async () => new { status = await db.Database.CanConnectAsync(cancellationToken) ? "ok" : "error" });

        var model = new
        {
            status = string.IsNullOrWhiteSpace(openAi.Value.Endpoint) ? "error" : "configured",
            chatDeployment = openAi.Value.ChatDeployment,
            embeddingDeployment = openAi.Value.EmbeddingDeployment,
        };

        return Results.Ok(new { azureAiSearch = index, sqlite, azureOpenAi = model });
    }

    private static async Task<object> CheckAsync<T>(Func<Task<T>> check)
    {
        try
        {
            return (await check())!;
        }
        catch (RequestFailedException ex)
        {
            return new { status = "error", code = ex.Status };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new { status = "error", type = ex.GetType().Name };
        }
    }
}
