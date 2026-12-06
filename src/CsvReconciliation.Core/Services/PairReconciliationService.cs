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
    private readonly ReconciliationOptions options;
    private readonly ICsvFileRepository csvFileRepository;
    private readonly ISummaryRepository summaryRepository;
    private readonly IRowComparisonService rowComparisonService;
    private readonly ILogger<PairReconciliationService> logger;

    public PairReconciliationService(
        IOptions<ReconciliationOptions> options,
        ICsvFileRepository csvFileRepository,
        ISummaryRepository summaryRepository,
        IRowComparisonService rowComparisonService,
        ILogger<PairReconciliationService> logger)
    {
        this.options = options.Value;
        this.csvFileRepository = csvFileRepository;
        this.summaryRepository = summaryRepository;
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
            var outputFolder = Path.Combine(options.OutputFolder, Path.GetFileNameWithoutExtension(pair.Name));
            var columns = CombineColumns(csvFileRepository.ReadColumns(pair.PathA), csvFileRepository.ReadColumns(pair.PathB));

            ComparisonResult result;
            using (var writers = CreateWriters(outputFolder, columns))
            {
                result = rowComparisonService.Compare(pair.PathA, pair.PathB, rule, writers);
            }

            var summary = new PairSummary
            {
                FileName = pair.Name,
                TotalA = result.TotalA,
                TotalB = result.TotalB,
                Matched = result.Matched,
                OnlyInA = result.OnlyInA,
                OnlyInB = result.OnlyInB,
                MalformedRows = result.MalformedRows,
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds
            };

            summaryRepository.Save(Path.Combine(outputFolder, "reconcile-summary.json"), summary);

            logger.LogInformation(
                "Finished {FileName} in {ProcessingTimeMs} ms: {Matched} matched, {OnlyInA} only in A, {OnlyInB} only in B, {MalformedRows} malformed",
                pair.Name, summary.ProcessingTimeMs, summary.Matched, summary.OnlyInA, summary.OnlyInB, summary.MalformedRows);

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
