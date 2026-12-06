using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Runs a full reconciliation. For now it loads the matching rule and pairs the files;
/// the file processing is added in later steps.
/// </summary>
public class ReconciliationService : IReconciliationService
{
    private readonly ReconciliationOptions options;
    private readonly IMatchingRuleRepository matchingRuleRepository;
    private readonly ICsvFileRepository csvFileRepository;
    private readonly IFilePairingService filePairingService;
    private readonly ILogger<ReconciliationService> logger;

    public ReconciliationService(
        IOptions<ReconciliationOptions> options,
        IMatchingRuleRepository matchingRuleRepository,
        ICsvFileRepository csvFileRepository,
        IFilePairingService filePairingService,
        ILogger<ReconciliationService> logger)
    {
        this.options = options.Value; // the settings are validated here; invalid settings throw OptionsValidationException
        this.matchingRuleRepository = matchingRuleRepository;
        this.csvFileRepository = csvFileRepository;
        this.filePairingService = filePairingService;
        this.logger = logger;
    }

    public async Task RunAsync()
    {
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

        logger.LogInformation("Pairing mode: by file name. Found {PairCount} file names.", pairs.Count);

        foreach (var pair in pairs)
        {
            if (pair.PathA == null)
            {
                logger.LogWarning("Missing file: {Name} exists only in FolderB.", pair.Name);
            }
            else if (pair.PathB == null)
            {
                logger.LogWarning("Missing file: {Name} exists only in FolderA.", pair.Name);
            }
            else
            {
                logger.LogInformation("Pair: {Name}", pair.Name);
            }
        }
    }
}
