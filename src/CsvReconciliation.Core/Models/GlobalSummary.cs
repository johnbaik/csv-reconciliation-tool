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

    public int TotalA { get; init; }

    public int TotalB { get; init; }

    public int Matched { get; init; }

    public int OnlyInA { get; init; }

    public int OnlyInB { get; init; }

    public int MalformedRows { get; init; }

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
