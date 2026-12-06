using System.Diagnostics;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Runs a full reconciliation: pairs the files, reconciles the pairs in parallel and writes global-summary.json.
/// </summary>
public class ReconciliationService : IReconciliationService
{
    private const string PairingMode = "ByFileName";

    private readonly ReconciliationOptions options;
    private readonly IMatchingRuleRepository matchingRuleRepository;
    private readonly ICsvFileRepository csvFileRepository;
    private readonly ISummaryRepository summaryRepository;
    private readonly IFilePairingService filePairingService;
    private readonly IPairReconciliationService pairReconciliationService;
    private readonly ILogger<ReconciliationService> logger;

    public ReconciliationService(
        IOptions<ReconciliationOptions> options,
        IMatchingRuleRepository matchingRuleRepository,
        ICsvFileRepository csvFileRepository,
        ISummaryRepository summaryRepository,
        IFilePairingService filePairingService,
        IPairReconciliationService pairReconciliationService,
        ILogger<ReconciliationService> logger)
    {
        this.options = options.Value; // the settings are validated here; invalid settings throw OptionsValidationException
        this.matchingRuleRepository = matchingRuleRepository;
        this.csvFileRepository = csvFileRepository;
        this.summaryRepository = summaryRepository;
        this.filePairingService = filePairingService;
        this.pairReconciliationService = pairReconciliationService;
        this.logger = logger;
    }

    public async Task RunAsync()
    {
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Starting reconciliation. FolderA={FolderA}, FolderB={FolderB}, Rules={RulesPath}, Output={OutputFolder}, DegreeOfParallelism={DegreeOfParallelism}",
            options.FolderA, options.FolderB, options.RulesPath, options.OutputFolder, options.DegreeOfParallelism);

        var rule = await matchingRuleRepository.LoadAsync(options.RulesPath);

        logger.LogInformation(
            "Matching on {Fields}. CaseSensitive={CaseSensitive}, Trim={Trim}",
            string.Join(" + ", rule.MatchingFields), rule.CaseSensitive, rule.Trim);

        var filesA = csvFileRepository.ListCsvFiles(options.FolderA);
        var filesB = csvFileRepository.ListCsvFiles(options.FolderB);
        var pairs = filePairingService.PairByFileName(filesA, filesB);

        logger.LogInformation("Pairing mode: {PairingMode}. Found {PairCount} file names.", PairingMode, pairs.Count);

        var completePairs = new List<FilePair>();
        var missingFiles = new List<MissingFile>();

        foreach (var pair in pairs)
        {
            if (pair.PathA == null)
            {
                logger.LogWarning("Missing file: {FileName} exists only in FolderB.", pair.Name);
                missingFiles.Add(new MissingFile { FileName = pair.Name, MissingIn = "FolderA" });
            }
            else if (pair.PathB == null)
            {
                logger.LogWarning("Missing file: {FileName} exists only in FolderA.", pair.Name);
                missingFiles.Add(new MissingFile { FileName = pair.Name, MissingIn = "FolderB" });
            }
            else
            {
                completePairs.Add(pair);
            }
        }

        // The pairs run in parallel, at most DegreeOfParallelism at the same time.
        // Each pair writes only its own slot of the array, so no lock is needed.
        var pairSummaries = new PairSummary[completePairs.Count];
        var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = options.DegreeOfParallelism };

        Parallel.For(0, completePairs.Count, parallelOptions, i =>
        {
            pairSummaries[i] = pairReconciliationService.Reconcile(completePairs[i], rule);
        });

        var globalSummary = CreateGlobalSummary(pairSummaries.ToList(), missingFiles, stopwatch.ElapsedMilliseconds);
        summaryRepository.Save(Path.Combine(options.OutputFolder, "global-summary.json"), globalSummary);

        logger.LogInformation(
            "Finished reconciliation in {ProcessingTimeMs} ms: {Matched} matched, {OnlyInA} only in A, {OnlyInB} only in B, {MalformedRows} malformed, {MissingFiles} missing files",
            globalSummary.ProcessingTimeMs, globalSummary.Matched, globalSummary.OnlyInA, globalSummary.OnlyInB,
            globalSummary.MalformedRows, globalSummary.MissingFiles.Count);
    }

    /// <summary>
    /// Adds up the counts of all pairs, after all of them have finished.
    /// </summary>
    private static GlobalSummary CreateGlobalSummary(List<PairSummary> pairSummaries, List<MissingFile> missingFiles, long processingTimeMs)
    {
        var totalA = 0;
        var totalB = 0;
        var matched = 0;
        var onlyInA = 0;
        var onlyInB = 0;
        var malformedRows = 0;

        foreach (var pairSummary in pairSummaries)
        {
            totalA += pairSummary.TotalA;
            totalB += pairSummary.TotalB;
            matched += pairSummary.Matched;
            onlyInA += pairSummary.OnlyInA;
            onlyInB += pairSummary.OnlyInB;
            malformedRows += pairSummary.MalformedRows;
        }

        return new GlobalSummary
        {
            PairingMode = PairingMode,
            TotalA = totalA,
            TotalB = totalB,
            Matched = matched,
            OnlyInA = onlyInA,
            OnlyInB = onlyInB,
            MalformedRows = malformedRows,
            ProcessingTimeMs = processingTimeMs,
            Files = pairSummaries,
            MissingFiles = missingFiles
        };
    }
}
