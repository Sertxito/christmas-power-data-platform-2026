namespace ScienceActivityAgent.Infrastructure.Options;

public sealed class AzureSearchOptions
{
    public const string SectionName = "AzureSearch";

    public string Endpoint { get; set; } = "";

    public string IndexName { get; set; } = "science-experiments-v1";
}

public sealed class AzureOpenAiOptions
{
    public const string SectionName = "AzureOpenAI";

    public string Endpoint { get; set; } = "";

    public string ChatDeployment { get; set; } = "gpt-4.1";

    public string EmbeddingDeployment { get; set; } = "text-embedding-3-small";
}

// Solo se registra en Development. Los fallos y retrasos son inducidos y se etiquetan como tales.
public sealed class DemoFaultOptions
{
    public const string SectionName = "DemoFaults";

    public int SearchDelayMs { get; set; }

    public bool FailGetExperimentDetails { get; set; }
}
