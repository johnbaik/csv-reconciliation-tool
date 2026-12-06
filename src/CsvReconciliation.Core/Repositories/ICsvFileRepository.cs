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
    /// The size of a file in bytes.
    /// </summary>
    long GetFileSize(string path);

    /// <summary>
    /// Deletes a folder and everything in it, e.g. the bucket files of a large pair.
    /// </summary>
    void DeleteFolder(string folder);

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
    /// Creates an output file (matched.csv, ...) with the given columns and returns a writer for its rows.
    /// It always has a header row.
    /// The caller disposes the writer to close the file.
    /// </summary>
    CsvFileWriter CreateOutputWriter(string path, List<string> columns);

    /// <summary>
    /// Creates a part (bucket) of a large input file. It is written like the input files, with a header row
    /// only when the input files have one, so ReadRows reads it back the same way.
    /// The caller disposes the writer to close the file.
    /// </summary>
    CsvFileWriter CreateBucketWriter(string path, List<string> columns);
}
