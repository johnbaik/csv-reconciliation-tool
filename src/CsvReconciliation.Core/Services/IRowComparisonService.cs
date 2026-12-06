using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Compares the rows of two CSV files and writes each row to the matching output file.
/// </summary>
public interface IRowComparisonService
{
    /// <summary>
    /// Writes the rows found in both files to matchedWriter, and the other rows to onlyInAWriter or onlyInBWriter.
    /// The FolderB file is loaded in memory; the FolderA file is read one row at a time.
    /// </summary>
    ComparisonResult Compare(
        string pathA,
        string pathB,
        MatchingRule rule,
        CsvFileWriter matchedWriter,
        CsvFileWriter onlyInAWriter,
        CsvFileWriter onlyInBWriter);
}
