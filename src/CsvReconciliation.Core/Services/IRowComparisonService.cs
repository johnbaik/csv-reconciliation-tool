using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Compares the rows of two CSV files and writes each row to the matching output file.
/// </summary>
public interface IRowComparisonService
{
    /// <summary>
    /// Writes the rows found in both files to matched.csv, the other rows to only-in-folderA.csv or only-in-folderB.csv,
    /// and the malformed rows to errors.csv.
    /// The FolderB file is loaded in memory; the FolderA file is read one row at a time.
    /// </summary>
    ComparisonResult Compare(string pathA, string pathB, MatchingRule rule, PairOutputWriters writers);
}
