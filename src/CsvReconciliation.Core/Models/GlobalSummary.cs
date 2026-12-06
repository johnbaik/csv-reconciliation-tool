namespace CsvReconciliation.Core.Models;

/// <summary>
/// The result of the whole run, written to global-summary.json: the totals of all file pairs,
/// the result of each pair and the missing files.
/// </summary>
public record GlobalSummary
{
    /// <summary>
    /// How the files of FolderA and FolderB were paired.
    /// </summary>
    public string PairingMode { get; init; } = string.Empty;

    /// <summary>
    /// The row counts of all pairs added together.
    /// </summary>
    public RowCounts Totals { get; init; } = new RowCounts();

    /// <summary>
    /// How long the whole run took, in milliseconds.
    /// </summary>
    public long ProcessingTimeMs { get; init; }

    /// <summary>
    /// The result of each file pair.
    /// </summary>
    public List<PairSummary> Files { get; init; } = new List<PairSummary>();

    /// <summary>
    /// The files that exist in only one folder.
    /// </summary>
    public List<MissingFile> MissingFiles { get; init; } = new List<MissingFile>();
}
