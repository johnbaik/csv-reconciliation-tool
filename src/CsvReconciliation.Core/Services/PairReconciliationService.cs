using System.Diagnostics;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Reconciles one file pair. Its output goes to its own folder, e.g. output/Orders/.
/// </summary>
public class PairReconciliationService : IPairReconciliationService
{
    private const long BytesPerMb = 1024 * 1024;

    private readonly ReconciliationOptions options;
    private readonly ICsvFileRepository csvFileRepository;
    private readonly ISummaryRepository summaryRepository;
    private readonly IPartitionService partitionService;
    private readonly IRowComparisonService rowComparisonService;
    private readonly ILogger<PairReconciliationService> logger;

    public PairReconciliationService(
        IOptions<ReconciliationOptions> options,
        ICsvFileRepository csvFileRepository,
        ISummaryRepository summaryRepository,
        IPartitionService partitionService,
        IRowComparisonService rowComparisonService,
        ILogger<PairReconciliationService> logger)
    {
        this.options = options.Value;
        this.csvFileRepository = csvFileRepository;
        this.summaryRepository = summaryRepository;
        this.partitionService = partitionService;
        this.rowComparisonService = rowComparisonService;
        this.logger = logger;
    }

    public PairSummary Reconcile(FilePair pair, MatchingRule rule)
    {
        if (pair.PathA == null || pair.PathB == null)
        {
            throw new ArgumentException($"The pair {pair.Name} is missing a file.", nameof(pair));
        }

        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Started {FileName}", pair.Name);

        try
        {
            var columnsA = csvFileRepository.ReadColumns(pair.PathA);
            var columnsB = csvFileRepository.ReadColumns(pair.PathB);

            // Without a rule field, every row of the file would get an empty key and the result would mean nothing,
            // so the pair is not compared. This is checked before any output file is created.
            var missingField = FindMissingRuleField(rule, columnsA, pair.PathA) ?? FindMissingRuleField(rule, columnsB, pair.PathB);
            if (missingField != null)
            {
                logger.LogWarning("{MissingField}: the pair {FileName} is skipped.", missingField, pair.Name);
                return new PairSummary { FileName = pair.Name, ProcessingTimeMs = stopwatch.ElapsedMilliseconds, Error = missingField };
            }

            var outputFolder = Path.Combine(options.OutputFolder, GetOutputFolderName(pair.Name));
            var columns = CombineColumns(columnsA, columnsB);

            RowCounts counts;
            using (var writers = CreateWriters(outputFolder, columns))
            {
                if (IsLarge(pair.PathA, pair.PathB))
                {
                    counts = CompareInParts(pair, outputFolder, rule, writers);
                }
                else
                {
                    counts = rowComparisonService.Compare(pair.PathA, pair.PathB, rule, writers);
                }
            }

            var summary = new PairSummary
            {
                FileName = pair.Name,
                Counts = counts,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds
            };

            summaryRepository.Save(Path.Combine(outputFolder, "reconcile-summary.json"), summary);

            logger.LogInformation(
                "Finished {FileName} in {ProcessingTimeMs} ms: {Matched} matched, {OnlyInA} only in A, {OnlyInB} only in B, {MalformedRows} malformed",
                pair.Name, summary.ProcessingTimeMs, counts.Matched, counts.OnlyInA, counts.OnlyInB, counts.MalformedRows);

            return summary;
        }
        catch (IOException ex)
        {
            return CreateFailedSummary(pair, ex, stopwatch);
        }
        catch (UnauthorizedAccessException ex)
        {
            return CreateFailedSummary(pair, ex, stopwatch);
        }
    }

    /// <summary>
    /// Returns a message for the first field of the rule that is not a column of the file, or null when all of them are.
    /// </summary>
    private static string? FindMissingRuleField(MatchingRule rule, List<string> columns, string path)
    {
        foreach (var field in rule.MatchingFields)
        {
            if (!columns.Contains(field))
            {
                return $"{field} is not a column of {path}";
            }
        }

        return null;
    }

    /// <summary>
    /// The folder of the pair's output: the pair name without ".csv", e.g. Orders.csv → Orders, Orders-Customers.csv → Orders-Customers.
    /// </summary>
    private static string GetOutputFolderName(string pairName)
    {
        if (pairName.EndsWith(".csv"))
        {
            return pairName.Substring(0, pairName.Length - ".csv".Length);
        }

        return pairName;
    }

    /// <summary>
    /// A pair is large when one of its files is bigger than LargeFileThresholdMb.
    /// </summary>
    private bool IsLarge(string pathA, string pathB)
    {
        var thresholdBytes = options.LargeFileThresholdMb * BytesPerMb;
        return csvFileRepository.GetFileSize(pathA) > thresholdBytes || csvFileRepository.GetFileSize(pathB) > thresholdBytes;
    }

    /// <summary>
    /// Splits both files into WorkerCount buckets by row key, so bucket i of A only needs to be compared with
    /// bucket i of B. The buckets are compared in parallel, at most WorkerCount at the same time, and all of them
    /// write to the same output files (the writers have a lock). The buckets are deleted at the end.
    /// </summary>
    private RowCounts CompareInParts(FilePair pair, string outputFolder, MatchingRule rule, PairOutputWriters writers)
    {
        var partCount = options.WorkerCount;
        var bucketFolder = Path.Combine(outputFolder, "buckets");

        logger.LogInformation(
            "{FileName} is larger than {LargeFileThresholdMb} MB: splitting it into {PartCount} parts",
            pair.Name, options.LargeFileThresholdMb, partCount);

        try
        {
            var bucketsA = partitionService.Split(pair.PathA!, PairOutputWriters.SideA, rule, partCount, bucketFolder, writers);
            var bucketsB = partitionService.Split(pair.PathB!, PairOutputWriters.SideB, rule, partCount, bucketFolder, writers);

            // One empty slot per part. Part i runs on its own thread and fills only slot i, so the threads never
            // write to the same place and no lock is needed (a List.Add from many threads at once is not safe).
            var partCounts = new RowCounts[partCount];
            var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = partCount };

            Parallel.For(0, partCount, parallelOptions, i =>
            {
                var partName = $"{pair.Name} part {i + 1} of {partCount}";
                logger.LogInformation("Comparing {PartName}", partName);
                partCounts[i] = rowComparisonService.Compare(bucketsA.BucketPaths[i], bucketsB.BucketPaths[i], rule, writers);
                logger.LogInformation("Compared {PartName}", partName);
            });

            // The counts of all parts added together, plus the malformed rows found while splitting.
            return new RowCounts
            {
                TotalA = partCounts.Sum(part => part.TotalA),
                TotalB = partCounts.Sum(part => part.TotalB),
                Matched = partCounts.Sum(part => part.Matched),
                OnlyInA = partCounts.Sum(part => part.OnlyInA),
                OnlyInB = partCounts.Sum(part => part.OnlyInB),
                MalformedRows = bucketsA.MalformedRows + bucketsB.MalformedRows + partCounts.Sum(part => part.MalformedRows)
            };
        }
        finally
        {
            csvFileRepository.DeleteFolder(bucketFolder);
        }
    }

    /// <summary>
    /// The output files use the columns of both files: the columns of A, then the columns that only B has.
    /// So a column that one file does not have is written as an empty value.
    /// </summary>
    private static List<string> CombineColumns(List<string> columnsA, List<string> columnsB)
    {
        var columns = new List<string>(columnsA);

        foreach (var column in columnsB)
        {
            if (!columns.Contains(column))
            {
                columns.Add(column);
            }
        }

        return columns;
    }

    private PairOutputWriters CreateWriters(string outputFolder, List<string> columns)
    {
        return new PairOutputWriters(
            csvFileRepository.CreateOutputWriter(Path.Combine(outputFolder, "matched.csv"), RowComparisonService.MatchedColumns(columns)),
            csvFileRepository.CreateOutputWriter(Path.Combine(outputFolder, "only-in-folderA.csv"), columns),
            csvFileRepository.CreateOutputWriter(Path.Combine(outputFolder, "only-in-folderB.csv"), columns),
            csvFileRepository.CreateOutputWriter(Path.Combine(outputFolder, "errors.csv"), PairOutputWriters.ErrorColumns()));
    }

    /// <summary>
    /// A file that cannot be read stops only its own pair: the error is logged and the other pairs continue.
    /// </summary>
    private PairSummary CreateFailedSummary(FilePair pair, Exception exception, Stopwatch stopwatch)
    {
        logger.LogError(exception, "Could not read the files of {FileName}", pair.Name);

        return new PairSummary
        {
            FileName = pair.Name,
            ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
            Error = exception.Message
        };
    }
}
