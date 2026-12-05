using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Builds a record's key from the rule's matching fields, after trimming and case normalization.
/// </summary>
public class RecordKeyBuilder : IRecordKeyBuilder
{
    // Separates the values of a composite key, e.g. "JOHN-SMITH".
    private const char FieldSeparator = '-';

    public string BuildKey(IReadOnlyDictionary<string, string> record, MatchingRule rule)
    {
        var values = new List<string>();

        foreach (var field in rule.MatchingFields)
        {
            values.Add(Normalize(GetValue(record, field), rule));
        }

        return string.Join(FieldSeparator, values);
    }

    /// <summary>
    /// A column that the record does not have counts as an empty value.
    /// </summary>
    private static string GetValue(IReadOnlyDictionary<string, string> record, string field)
    {
        if (record.TryGetValue(field, out var value))
        {
            return value;
        }

        return string.Empty;
    }

    private static string Normalize(string value, MatchingRule rule)
    {
        if (rule.Trim)
        {
            value = value.Trim();
        }

        if (!rule.CaseSensitive)
        {
            value = value.ToUpperInvariant();
        }

        return value;
    }
}
