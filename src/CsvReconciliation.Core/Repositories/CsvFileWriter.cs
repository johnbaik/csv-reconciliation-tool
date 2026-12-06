using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Writes rows to a new CSV file. The column names are written first, as the header row.
/// One writer is used by one thread at a time.
/// </summary>
public class CsvFileWriter : IDisposable
{
    private readonly CsvWriter csvWriter;
    private readonly List<string> columns;

    public CsvFileWriter(string path, List<string> columns, string delimiter)
    {
        var folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter
        };

        csvWriter = new CsvWriter(new StreamWriter(path), configuration);
        this.columns = columns;

        foreach (var column in columns)
        {
            csvWriter.WriteField(column);
        }

        csvWriter.NextRecord();
    }

    /// <summary>
    /// Writes one row in the order of the columns. A column the row does not have is written as an empty value.
    /// </summary>
    public void WriteRow(IReadOnlyDictionary<string, string> values)
    {
        foreach (var column in columns)
        {
            if (values.TryGetValue(column, out var value))
            {
                csvWriter.WriteField(value);
            }
            else
            {
                csvWriter.WriteField(string.Empty);
            }
        }

        csvWriter.NextRecord();
    }

    public void Dispose()
    {
        csvWriter.Dispose(); // also closes the file
    }
}
