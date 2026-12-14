using System.Text.Json;

namespace ScienceActivityAgent.Infrastructure;

public static class CatalogJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
    };
}
