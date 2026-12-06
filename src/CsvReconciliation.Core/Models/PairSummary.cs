namespace CsvReconciliation.Core.Models;

/// <summary>
/// The result of one file pair, written to its reconcile-summary.json.
/// </summary>
public record PairSummary
{
    /// <summary>
    /// The file name, e.g. Orders.csv.
    /// </summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>
    /// The row counts of the pair.
    /// </summary>
    public RowCounts Counts { get; init; } = new RowCounts();

    /// <summary>
    /// How long the pair took, in milliseconds.
    /// </summary>
    public long ProcessingTimeMs { get; init; }

    /// <summary>
    /// Why the pair could not be processed (e.g. a file could not be read), or null when it was processed.
    /// </summary>
    public string? Error { get; init; }
}
