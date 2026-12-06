namespace CsvReconciliation.Core.Models;

/// <summary>
/// The row counts of a comparison. It is a class and not a record because the counts go up while the rows are compared.
/// </summary>
public class RowCounts
{
    /// <summary>
    /// Number of rows read from the FolderA file.
    /// </summary>
    public int TotalA { get; set; }

    /// <summary>
    /// Number of rows read from the FolderB file.
    /// </summary>
    public int TotalB { get; set; }

    /// <summary>
    /// Number of rows found in both files.
    /// </summary>
    public int Matched { get; set; }

    /// <summary>
    /// Number of rows found only in the FolderA file.
    /// </summary>
    public int OnlyInA { get; set; }

    /// <summary>
    /// Number of rows found only in the FolderB file.
    /// </summary>
    public int OnlyInB { get; set; }

    /// <summary>
    /// Number of malformed rows in both files. They are written to errors.csv and left out of the comparison.
    /// </summary>
    public int MalformedRows { get; set; }
}
