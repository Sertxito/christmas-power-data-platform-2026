using ScienceActivityAgent.Infrastructure.Search;
using Azure.AI.OpenAI;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Application.Telemetry;
using ScienceActivityAgent.Infrastructure.Options;

namespace ScienceActivityAgent.Infrastructure.Embeddings;

public sealed class AzureOpenAiEmbeddingService(AzureOpenAIClient client, AzureOpenAiOptions options) : IEmbeddingService
{
    public async Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken)
    {
        using var activity = ScienceActivityTelemetry.Source.StartActivity("embeddings.create");
        activity?.SetTag("gen_ai.request.model", options.EmbeddingDeployment);
        activity?.SetTag("embeddings.dimensions", ExperimentIndexSchema.Dimensions);
        activity?.SetTag("embeddings.input_chars", text.Length);

        var embeddingClient = client.GetEmbeddingClient(options.EmbeddingDeployment);
        var result = await embeddingClient.GenerateEmbeddingAsync(
            text,
            new OpenAI.Embeddings.EmbeddingGenerationOptions { Dimensions = ExperimentIndexSchema.Dimensions },
            cancellationToken);

        return result.Value.ToFloats().ToArray();
    }
}
