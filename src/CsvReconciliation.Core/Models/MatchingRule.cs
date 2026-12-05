namespace CsvReconciliation.Core.Models;

/// <summary>
/// Decides when a record from FolderA and a record from FolderB are the same record.
/// Loaded from the rules JSON file, e.g. { "matchingFields": ["InvoiceId"], "caseSensitive": false, "trim": true }
/// </summary>
public record MatchingRule
{
    /// <summary>
    /// The columns that identify a record: one field (e.g. InvoiceId) or two fields (e.g. FirstName + LastName).
    /// </summary>
    public List<string> MatchingFields { get; init; } = new List<string>();

    /// <summary>
    /// When false (the default), "abc" and "ABC" match.
    /// </summary>
    public bool CaseSensitive { get; init; }

    /// <summary>
    /// When true, spaces at the start and the end of a value are ignored, so " abc " and "abc" match.
    /// </summary>
    public bool Trim { get; init; }
}
