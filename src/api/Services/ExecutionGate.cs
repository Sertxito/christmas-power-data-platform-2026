namespace ScienceActivityAgent.Api.Services;

// Una ejecución activa por sesión de demo: una segunda petición recibe 409 en lugar de competir por el agente.
public sealed class ExecutionGate
{
    private readonly SemaphoreSlim semaphore = new(1, 1);

    public bool TryEnter() => semaphore.Wait(0);

    public void Exit() => semaphore.Release();
}

public sealed class AgentTimeoutOptions
{
    public int TimeoutSeconds { get; set; } = 60;
}
