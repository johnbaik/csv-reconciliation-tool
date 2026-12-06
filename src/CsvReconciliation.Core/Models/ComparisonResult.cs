namespace CsvReconciliation.Core.Models;

/// <summary>
/// The counts of one comparison between a file of FolderA and a file of FolderB.
/// </summary>
public record ComparisonResult
{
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
    /// Number of malformed rows in both files. They are written to errors.csv and left out of the comparison.
    /// </summary>
    public int MalformedRows { get; init; }
}
