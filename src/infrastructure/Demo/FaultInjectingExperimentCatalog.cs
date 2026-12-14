using System.Diagnostics;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Infrastructure.Options;

namespace ScienceActivityAgent.Infrastructure.Demo;

// Solo se registra en Development. Retraso y fallo son inducidos: quedan marcados en el span activo.
public sealed class FaultInjectingExperimentCatalog(IExperimentCatalog inner, DemoFaultOptions options) : IExperimentCatalog
{
    public async Task<IReadOnlyList<ExperimentSearchHit>> SearchAsync(ExperimentSearchQuery query, CancellationToken cancellationToken)
    {
        if (options.SearchDelayMs > 0)
        {
            Activity.Current?.SetTag("demo.induced_delay_ms", options.SearchDelayMs);
            await Task.Delay(options.SearchDelayMs, cancellationToken);
        }

        return await inner.SearchAsync(query, cancellationToken);
    }

    public async Task<ExperimentRecord?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        if (options.FailGetExperimentDetails)
        {
            Activity.Current?.SetTag("demo.induced_failure", true);
            throw new InvalidOperationException("Fallo inducido para la demo en get_experiment_details (DemoFaults:FailGetExperimentDetails).");
        }

        return await inner.GetByIdAsync(id, cancellationToken);
    }
}
