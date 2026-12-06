namespace CsvReconciliation.Core.Models;

/// <summary>
/// One row of a CSV file. A valid row has its values by column name; a malformed row has an Error.
/// </summary>
public record CsvRow
{
    /// <summary>
    /// Row number in the file, starting at 1. The header row counts too.
    /// </summary>
    public int RowNumber { get; init; }

    /// <summary>
    /// The row's values by column name. Empty for a malformed row.
    /// </summary>
    public Dictionary<string, string> Values { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Why the row is malformed, or null when the row is valid.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The row exactly as it is in the file, used to report malformed rows.
    /// </summary>
    public string RawText { get; init; } = string.Empty;
}
