using System.Text.Json;
using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Loads the matching rule from a JSON file.
/// </summary>
public class JsonMatchingRuleRepository : IMatchingRuleRepository
{
    private const int MaxMatchingFields = 2;

    // The rules file uses camelCase names ("matchingFields", "caseSensitive", "trim").
    private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    public async Task<MatchingRule> LoadAsync(string path)
    {
        MatchingRule? rule;

        try
        {
            await using var stream = File.OpenRead(path);
            rule = await JsonSerializer.DeserializeAsync<MatchingRule>(stream, jsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Rules file '{path}' is not valid JSON: {ex.Message}", ex);
        }

        if (rule == null)
        {
            throw new InvalidDataException($"Rules file '{path}' is empty.");
        }

        Validate(rule, path);

        return rule;
    }

    /// <summary>
    /// A rule matches on a single field or on a composite of two fields.
    /// </summary>
    private static void Validate(MatchingRule rule, string path)
    {
        if (rule.MatchingFields == null || rule.MatchingFields.Count == 0 || rule.MatchingFields.Count > MaxMatchingFields)
        {
            throw new InvalidDataException($"Rules file '{path}': 'matchingFields' must have 1 or {MaxMatchingFields} fields.");
        }

        foreach (var field in rule.MatchingFields)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new InvalidDataException($"Rules file '{path}': 'matchingFields' must not contain empty names.");
            }
        }
    }
}
