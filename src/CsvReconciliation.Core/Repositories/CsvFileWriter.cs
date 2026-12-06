using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Writes rows to a new CSV file. The column names are written first, as the header row.
/// Several threads can write to the same writer: the rows are written one at a time.
/// </summary>
public class CsvFileWriter : IDisposable
{
    private readonly CsvWriter csvWriter;
    private readonly List<string> columns;

    // When several threads write rows at the same time (e.g. the parts of a large file pair writing to the same
    // matched.csv), the lock lets one row be written completely before the next one starts.
    private readonly object writeLock = new object();

    /// <param name="writeHeader">False for files that are read back without a header row.</param>
    public CsvFileWriter(string path, List<string> columns, string delimiter, bool writeHeader)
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

        if (writeHeader)
        {
            foreach (var column in columns)
            {
                csvWriter.WriteField(column);
            }

            csvWriter.NextRecord();
        }
    }

    /// <summary>
    /// Writes one row in the order of the columns. A column the row does not have is written as an empty value.
    /// </summary>
    public void WriteRow(IReadOnlyDictionary<string, string> values)
    {
        lock (writeLock)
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
    }

    public void Dispose()
    {
        csvWriter.Dispose(); // also closes the file
    }
}
