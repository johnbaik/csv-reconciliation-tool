using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Reads and writes CSV files with CsvHelper.
/// </summary>
public class CsvFileRepository : ICsvFileRepository
{
    private readonly ReconciliationOptions options;

    public CsvFileRepository(IOptions<ReconciliationOptions> options)
    {
        this.options = options.Value;
    }

    public List<string> ListCsvFiles(string folder)
    {
        var files = Directory.GetFiles(folder, "*.csv").ToList();
        files.Sort();
        return files;
    }

    public long GetFileSize(string path)
    {
        return new FileInfo(path).Length;
    }

    public void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    public List<string> ReadColumns(string path)
    {
        using var reader = new StreamReader(path);
        using var parser = new CsvParser(reader, CreateConfiguration());

        if (!parser.Read())
        {
            return new List<string>(); // empty file
        }

        return GetColumns(parser.Record!);
    }

    public IEnumerable<CsvRow> ReadRows(string path)
    {
        var hasBadQuote = false;

        var configuration = CreateConfiguration();

        // By default, CsvHelper throws an exception when a field has a quote in the wrong place (e.g. INV"1),
        // and the reading of the whole file stops. We replace that default with our own function, which only
        // sets the flag. The parser calls it inside parser.Read(), while it reads the bad row. After Read()
        // returns, the loop below sees the flag, returns the row as malformed and resets the flag.
        configuration.BadDataFound = args => hasBadQuote = true;

        using var reader = new StreamReader(path);
        using var parser = new CsvParser(reader, configuration);

        List<string>? columns = null;

        while (parser.Read())
        {
            var fields = parser.Record!;

            if (columns == null)
            {
                columns = GetColumns(fields);

                if (options.HasHeader)
                {
                    continue; // the header row is not a record
                }
            }

            var rowNumber = parser.Row;
            var rawText = parser.RawRecord.TrimEnd('\r', '\n');

            // A malformed row does not stop the reading: it is returned with its Error set,
            // so the caller can log it or write it to errors.csv, and the reading continues with the next row.

            // Malformed row, case 1: a field has a quote in the wrong place, e.g. INV"1,10.
            if (hasBadQuote)
            {
                hasBadQuote = false;
                yield return CreateMalformedRow(rowNumber, rawText, "The row has a misplaced quote.");
                continue;
            }

            // Malformed row, case 2: the row has more or fewer fields than there are columns,
            // e.g. INV-1,10,extra when the columns are InvoiceId,Amount.
            if (fields.Length != columns.Count)
            {
                yield return CreateMalformedRow(rowNumber, rawText, $"The row has {fields.Length} fields, but there are {columns.Count} columns.");
                continue;
            }

            var values = new Dictionary<string, string>();
            for (var i = 0; i < columns.Count; i++)
            {
                values[columns[i]] = fields[i];
            }

            yield return new CsvRow { RowNumber = rowNumber, RawText = rawText, Values = values };
        }
    }

    public CsvFileWriter CreateOutputWriter(string path, List<string> columns)
    {
        return OpenWriter(path, columns, writeHeader: true);
    }

    public CsvFileWriter CreateBucketWriter(string path, List<string> columns)
    {
        return OpenWriter(path, columns, writeHeader: options.HasHeader);
    }

    /// <summary>
    /// Opens a new CSV file for writing, with the configured delimiter.
    /// </summary>
    private CsvFileWriter OpenWriter(string path, List<string> columns, bool writeHeader)
    {
        return new CsvFileWriter(path, columns, options.Delimiter, writeHeader);
    }

    private CsvConfiguration CreateConfiguration()
    {
        return new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = options.Delimiter
        };
    }

    /// <summary>
    /// With a header, the first row holds the column names. Without one, the columns are named Column1, Column2, ...
    /// </summary>
    private List<string> GetColumns(string[] firstRow)
    {
        if (options.HasHeader)
        {
            return firstRow.ToList();
        }

        var columns = new List<string>();
        for (var i = 1; i <= firstRow.Length; i++)
        {
            columns.Add($"Column{i}");
        }

        return columns;
    }

    private static CsvRow CreateMalformedRow(int rowNumber, string rawText, string error)
    {
        return new CsvRow { RowNumber = rowNumber, RawText = rawText, Error = error };
    }
}
