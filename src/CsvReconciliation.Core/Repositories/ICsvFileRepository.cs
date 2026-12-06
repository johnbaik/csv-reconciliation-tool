using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Reads CSV files, using the delimiter and header settings.
/// </summary>
public interface ICsvFileRepository
{
    /// <summary>
    /// The file's column names: the header row, or Column1, Column2, ... when the files have no header.
    /// </summary>
    List<string> ReadColumns(string path);

    /// <summary>
    /// Reads the rows one at a time, so the whole file is never loaded in memory.
    /// Malformed rows are returned too, with their Error set.
    /// </summary>
    IEnumerable<CsvRow> ReadRows(string path);
}
