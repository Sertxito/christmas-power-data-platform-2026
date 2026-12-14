using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ScienceActivityAgent.Application.Telemetry;

namespace ScienceActivityAgent.Observability;

public static class ObservabilityExtensions
{
    public const string ServiceName = "science-activity-api";

    // Microsoft Agent Framework emite sus spans con el nombre de fuente que se le pasa en UseOpenTelemetry.
    public static IServiceCollection AddScienceActivityObservability(this IServiceCollection services, IConfiguration configuration)
    {
        var endpoint = configuration["OpenTelemetry:Otlp:Endpoint"] ?? "http://localhost:4317";

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(ServiceName))
            .WithTracing(tracing => tracing
                .AddSource(ScienceActivityTelemetry.SourceName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(options =>
                {
                    options.Endpoint = new Uri(endpoint);
                    options.Protocol = OtlpExportProtocol.Grpc;
                }));

        return services;
    }
}
