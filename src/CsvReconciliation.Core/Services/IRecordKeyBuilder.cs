using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Builds the key that identifies a record. Two records match when their keys are equal.
/// </summary>
public interface IRecordKeyBuilder
{
    /// <param name="record">The record's values by column name.</param>
    /// <param name="rule">Which columns form the key, and how their values are normalized.</param>
    string BuildKey(IReadOnlyDictionary<string, string> record, MatchingRule rule);
}
