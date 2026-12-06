using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Reads and writes CSV files, using the delimiter and header settings.
/// </summary>
public interface ICsvFileRepository
{
    /// <summary>
    /// The paths of the .csv files in a folder, sorted by name.
    /// </summary>
    List<string> ListCsvFiles(string folder);

    /// <summary>
    /// The file's column names: the header row, or Column1, Column2, ... when the files have no header.
    /// </summary>
    List<string> ReadColumns(string path);

    /// <summary>
    /// Reads the rows one at a time, so the whole file is never loaded in memory.
    /// Malformed rows are returned too, with their Error set.
    /// </summary>
    IEnumerable<CsvRow> ReadRows(string path);

    /// <summary>
    /// Creates a CSV file with the given columns and returns a writer for its rows.
    /// The caller disposes the writer to close the file.
    /// </summary>
    CsvFileWriter CreateWriter(string path, List<string> columns);
}
