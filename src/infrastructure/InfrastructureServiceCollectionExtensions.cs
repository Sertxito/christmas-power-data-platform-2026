using Microsoft.Extensions.Options;
using Azure.AI.OpenAI;
using Azure.Core;
using Azure.Identity;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Infrastructure.Demo;
using ScienceActivityAgent.Infrastructure.Embeddings;
using ScienceActivityAgent.Infrastructure.Options;
using ScienceActivityAgent.Infrastructure.Persistence;
using ScienceActivityAgent.Infrastructure.Search;

namespace ScienceActivityAgent.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddScienceActivityInfrastructure(this IServiceCollection services, IConfiguration configuration, bool enableDemoFaults)
    {
        services.AddOptions<AzureSearchOptions>()
            .Bind(configuration.GetSection(AzureSearchOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Endpoint), "AzureSearch:Endpoint es obligatorio.")
            .ValidateOnStart();
        services.AddOptions<AzureOpenAiOptions>()
            .Bind(configuration.GetSection(AzureOpenAiOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Endpoint), "AzureOpenAI:Endpoint es obligatorio.")
            .ValidateOnStart();
        services.AddOptions<DemoFaultOptions>().Bind(configuration.GetSection(DemoFaultOptions.SectionName));

        services.AddSingleton<TokenCredential>(_ => new DefaultAzureCredential());

        services.AddSingleton(sp =>
        {
            var search = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureSearchOptions>>().Value;
            return new SearchIndexClient(new Uri(search.Endpoint), sp.GetRequiredService<TokenCredential>());
        });

        services.AddSingleton(sp =>
        {
            var search = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureSearchOptions>>().Value;
            return new SearchClient(new Uri(search.Endpoint), search.IndexName, sp.GetRequiredService<TokenCredential>());
        });

        services.AddSingleton(sp =>
        {
            var openAi = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureOpenAiOptions>>().Value;
            return new AzureOpenAIClient(new Uri(openAi.Endpoint), sp.GetRequiredService<TokenCredential>());
        });

        services.AddSingleton<IChatClient>(sp =>
        {
            var openAi = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureOpenAiOptions>>().Value;
            return sp.GetRequiredService<AzureOpenAIClient>().GetChatClient(openAi.ChatDeployment).AsIChatClient();
        });

        services.AddSingleton<IEmbeddingService>(sp => new AzureOpenAiEmbeddingService(
            sp.GetRequiredService<AzureOpenAIClient>(),
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureOpenAiOptions>>().Value));

        services.AddSingleton<IExperimentCatalog>(sp =>
        {
            IExperimentCatalog catalog = new AzureSearchExperimentCatalog(
                sp.GetRequiredService<SearchClient>(),
                sp.GetRequiredService<IEmbeddingService>(),
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureSearchOptions>>().Value);

            if (enableDemoFaults)
            {
                catalog = new FaultInjectingExperimentCatalog(catalog, sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DemoFaultOptions>>().Value);
            }

            return catalog;
        });

        services.AddSingleton(sp => new ExperimentIndexLoader(
            sp.GetRequiredService<SearchIndexClient>(),
            sp.GetRequiredService<SearchClient>(),
            sp.GetRequiredService<IEmbeddingService>(),
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AzureSearchOptions>>().Value.IndexName,
            sp.GetRequiredService<ILogger<ExperimentIndexLoader>>()));

        services.AddDbContext<ActivityDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Activities")));
        services.AddScoped<IActivityRepository, SqliteActivityRepository>();

        return services;
    }
}
