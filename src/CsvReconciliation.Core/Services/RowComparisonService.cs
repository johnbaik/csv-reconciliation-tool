using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Compares the rows of two CSV files by their key (see RowKeyService).
/// </summary>
public class RowComparisonService : IRowComparisonService
{
    // In matched.csv every column appears twice, once per side, e.g. "A.Amount" and "B.Amount".
    public const string ColumnPrefixA = "A.";
    public const string ColumnPrefixB = "B.";

    private readonly ICsvFileRepository csvFileRepository;
    private readonly IRowKeyService keyService;

    public RowComparisonService(ICsvFileRepository csvFileRepository, IRowKeyService keyService)
    {
        this.csvFileRepository = csvFileRepository;
        this.keyService = keyService;
    }

    public ComparisonResult Compare(
        string pathA,
        string pathB,
        MatchingRule rule,
        CsvFileWriter matchedWriter,
        CsvFileWriter onlyInAWriter,
        CsvFileWriter onlyInBWriter)
    {
        // 1. Load the rows of B, grouped by key. Several rows can have the same key, so each key keeps a queue of rows.
        var rowsB = new Dictionary<string, Queue<Dictionary<string, string>>>();
        var totalB = 0;

        foreach (var row in csvFileRepository.ReadRows(pathB))
        {
            if (row.Error != null)
            {
                continue; // malformed rows are reported before the comparison
            }

            var key = keyService.BuildKey(row.Values, rule);

            if (!rowsB.ContainsKey(key))
            {
                rowsB[key] = new Queue<Dictionary<string, string>>();
            }

            rowsB[key].Enqueue(row.Values);
            totalB++;
        }

        // 2. Read the rows of A one at a time. A row of A matches the next unused row of B with the same key.
        var totalA = 0;
        var matched = 0;
        var onlyInA = 0;

        foreach (var row in csvFileRepository.ReadRows(pathA))
        {
            if (row.Error != null)
            {
                continue; // malformed rows are reported before the comparison
            }

            totalA++;
            var key = keyService.BuildKey(row.Values, rule);

            if (rowsB.TryGetValue(key, out var candidates) && candidates.Count > 0)
            {
                var rowB = candidates.Dequeue();
                matchedWriter.WriteRow(CombineRows(row.Values, rowB));
                matched++;
            }
            else
            {
                onlyInAWriter.WriteRow(row.Values);
                onlyInA++;
            }
        }

        // 3. The rows of B that no row of A matched.
        var onlyInB = 0;

        foreach (var candidates in rowsB.Values)
        {
            foreach (var rowB in candidates)
            {
                onlyInBWriter.WriteRow(rowB);
                onlyInB++;
            }
        }

        return new ComparisonResult
        {
            TotalA = totalA,
            TotalB = totalB,
            Matched = matched,
            OnlyInA = onlyInA,
            OnlyInB = onlyInB
        };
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
}
