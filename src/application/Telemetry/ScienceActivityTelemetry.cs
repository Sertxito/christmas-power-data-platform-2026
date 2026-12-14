using System.Diagnostics;

namespace ScienceActivityAgent.Application.Telemetry;

public static class ScienceActivityTelemetry
{
    public const string SourceName = "ScienceActivityAgent";

    public static readonly ActivitySource Source = new(SourceName);
}
