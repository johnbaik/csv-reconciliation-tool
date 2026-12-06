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
    /// Number of rows read from the FolderA file.
    /// </summary>
    public int TotalA { get; init; }

    /// <summary>
    /// Number of rows read from the FolderB file.
    /// </summary>
    public int TotalB { get; init; }

    /// <summary>
    /// Number of rows found in both files.
    /// </summary>
    public int Matched { get; init; }

    /// <summary>
    /// Number of rows found only in the FolderA file.
    /// </summary>
    public int OnlyInA { get; init; }

    /// <summary>
    /// Number of rows found only in the FolderB file.
    /// </summary>
    public int OnlyInB { get; init; }

    /// <summary>
    /// Number of malformed rows in both files.
    /// </summary>
    public int MalformedRows { get; init; }

    /// <summary>
    /// How long the pair took, in milliseconds.
    /// </summary>
    public long ProcessingTimeMs { get; init; }

    /// <summary>
    /// Why the pair could not be processed (e.g. a file could not be read), or null when it was processed.
    /// </summary>
    public string? Error { get; init; }
}
