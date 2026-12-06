namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// The four output CSV files of one file pair. Disposing it closes all four files.
/// </summary>
public class PairOutputWriters : IDisposable
{
    // The columns of errors.csv.
    public const string SideColumn = "Side";
    public const string RowNumberColumn = "RowNumber";
    public const string ErrorColumn = "Error";
    public const string RawTextColumn = "RawText";

    public PairOutputWriters(CsvFileWriter matched, CsvFileWriter onlyInA, CsvFileWriter onlyInB, CsvFileWriter errors)
    {
        Matched = matched;
        OnlyInA = onlyInA;
        OnlyInB = onlyInB;
        Errors = errors;
    }

    /// <summary>
    /// matched.csv: rows found in both files.
    /// </summary>
    public CsvFileWriter Matched { get; }

    /// <summary>
    /// only-in-folderA.csv: rows found only in the FolderA file.
    /// </summary>
    public CsvFileWriter OnlyInA { get; }

    /// <summary>
    /// only-in-folderB.csv: rows found only in the FolderB file.
    /// </summary>
    public CsvFileWriter OnlyInB { get; }

    /// <summary>
    /// errors.csv: malformed rows of both files.
    /// </summary>
    public CsvFileWriter Errors { get; }

    public static List<string> ErrorColumns()
    {
        return new List<string> { SideColumn, RowNumberColumn, ErrorColumn, RawTextColumn };
    }

    public void Dispose()
    {
        Matched.Dispose();
        OnlyInA.Dispose();
        OnlyInB.Dispose();
        Errors.Dispose();
    }
}
