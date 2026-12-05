using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Loads the matching rule from a file.
/// </summary>
public interface IMatchingRuleRepository
{
    /// <summary>
    /// Reads and checks the rule. Throws InvalidDataException when the file content is not a valid rule.
    /// </summary>
    Task<MatchingRule> LoadAsync(string path);
}
