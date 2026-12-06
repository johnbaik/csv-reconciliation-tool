using System.Text.Json;
using System.Text.Json.Serialization;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Saves summaries as indented JSON files with camelCase names.
/// </summary>
public class JsonSummaryRepository : ISummaryRepository
{
    private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull // e.g. "error" only appears when there is one
    };

    public void Save<T>(string path, T summary)
    {
        var folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(summary, jsonOptions));
    }
}
