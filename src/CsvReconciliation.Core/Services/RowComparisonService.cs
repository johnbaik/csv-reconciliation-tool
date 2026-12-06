using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Compares the rows of two CSV files by their key (see RowKeyService).
/// </summary>
public class RowComparisonService : IRowComparisonService
{
    // In matched.csv every column appears twice, once per side, e.g. "A.Amount" and "B.Amount".
    public const string ColumnPrefixA = "A.";
    public const string ColumnPrefixB = "B.";

    // The values of the Side column in errors.csv.
    private const string SideA = "A";
    private const string SideB = "B";

    private readonly ICsvFileRepository csvFileRepository;
    private readonly IRowKeyService keyService;
    private readonly ILogger<RowComparisonService> logger;

    public RowComparisonService(ICsvFileRepository csvFileRepository, IRowKeyService keyService, ILogger<RowComparisonService> logger)
    {
        this.csvFileRepository = csvFileRepository;
        this.keyService = keyService;
        this.logger = logger;
    }

    /// <summary>
    /// The columns of matched.csv: every column once with "A." and once with "B.".
    /// </summary>
    public static List<string> MatchedColumns(List<string> columns)
    {
        var matchedColumns = new List<string>();

        foreach (var column in columns)
        {
            matchedColumns.Add(ColumnPrefixA + column);
        }

        foreach (var column in columns)
        {
            matchedColumns.Add(ColumnPrefixB + column);
        }

        return matchedColumns;
    }

    public ComparisonResult Compare(string pathA, string pathB, MatchingRule rule, PairOutputWriters writers)
    {
        var counts = new Counts();

        var rowsB = LoadRowsOfB(pathB, rule, writers, counts);
        MatchRowsOfA(pathA, rule, rowsB, writers, counts);
        WriteUnmatchedRowsOfB(rowsB, writers, counts);

        return new ComparisonResult
        {
            TotalA = counts.TotalA,
            TotalB = counts.TotalB,
            Matched = counts.Matched,
            OnlyInA = counts.OnlyInA,
            OnlyInB = counts.OnlyInB,
            MalformedRows = counts.MalformedRows
        };
    }

    /// <summary>
    /// Step 1: loads the rows of B, grouped by key.
    /// Several rows can have the same key, so each key keeps a queue of rows.
    /// </summary>
    private Dictionary<string, Queue<Dictionary<string, string>>> LoadRowsOfB(
        string pathB,
        MatchingRule rule,
        PairOutputWriters writers,
        Counts counts)
    {
        var rowsB = new Dictionary<string, Queue<Dictionary<string, string>>>();

        foreach (var row in csvFileRepository.ReadRows(pathB))
        {
            if (row.Error != null)
            {
                WriteMalformedRow(writers.Errors, SideB, pathB, row);
                counts.MalformedRows++;
                continue;
            }

            var key = keyService.BuildKey(row.Values, rule);

            if (!rowsB.ContainsKey(key))
            {
                rowsB[key] = new Queue<Dictionary<string, string>>();
            }

            rowsB[key].Enqueue(row.Values);
            counts.TotalB++;
        }

        return rowsB;
    }

    /// <summary>
    /// Step 2: reads the rows of A one at a time. A row of A matches the next unused row of B with the same key,
    /// and the matched row of B is taken out of its queue.
    /// </summary>
    private void MatchRowsOfA(
        string pathA,
        MatchingRule rule,
        Dictionary<string, Queue<Dictionary<string, string>>> rowsB,
        PairOutputWriters writers,
        Counts counts)
    {
        foreach (var row in csvFileRepository.ReadRows(pathA))
        {
            if (row.Error != null)
            {
                WriteMalformedRow(writers.Errors, SideA, pathA, row);
                counts.MalformedRows++;
                continue;
            }

            counts.TotalA++;
            var key = keyService.BuildKey(row.Values, rule);

            if (rowsB.TryGetValue(key, out var candidates) && candidates.Count > 0)
            {
                var rowB = candidates.Dequeue();
                writers.Matched.WriteRow(CombineRows(row.Values, rowB));
                counts.Matched++;
            }
            else
            {
                writers.OnlyInA.WriteRow(row.Values);
                counts.OnlyInA++;
            }
        }
    }

    /// <summary>
    /// Step 3: the rows of B still in a queue were not matched by any row of A.
    /// </summary>
    private static void WriteUnmatchedRowsOfB(
        Dictionary<string, Queue<Dictionary<string, string>>> rowsB,
        PairOutputWriters writers,
        Counts counts)
    {
        foreach (var candidates in rowsB.Values)
        {
            foreach (var rowB in candidates)
            {
                writers.OnlyInB.WriteRow(rowB);
                counts.OnlyInB++;
            }
        }
    }

    /// <summary>
    /// A malformed row is logged, written to errors.csv and left out of the comparison.
    /// </summary>
    private void WriteMalformedRow(CsvFileWriter errorsWriter, string side, string path, CsvRow row)
    {
        logger.LogWarning("Malformed row {RowNumber} in {File}: {Error}", row.RowNumber, path, row.Error);

        errorsWriter.WriteRow(new Dictionary<string, string>
        {
            [PairOutputWriters.SideColumn] = side,
            [PairOutputWriters.RowNumberColumn] = row.RowNumber.ToString(),
            [PairOutputWriters.ErrorColumn] = row.Error ?? string.Empty,
            [PairOutputWriters.RawTextColumn] = row.RawText
        });
    }

    /// <summary>
    /// One row of matched.csv: the columns of the A row as "A.column" and the columns of the B row as "B.column".
    /// </summary>
    private static Dictionary<string, string> CombineRows(Dictionary<string, string> rowA, Dictionary<string, string> rowB)
    {
        var combined = new Dictionary<string, string>();

        foreach (var column in rowA)
        {
            combined[ColumnPrefixA + column.Key] = column.Value;
        }

        foreach (var column in rowB)
        {
            combined[ColumnPrefixB + column.Key] = column.Value;
        }

        return combined;
    }

    /// <summary>
    /// The counts of one comparison, filled in by the three steps.
    /// </summary>
    private class Counts
    {
        public int TotalA;
        public int TotalB;
        public int Matched;
        public int OnlyInA;
        public int OnlyInB;
        public int MalformedRows;
    }
}
