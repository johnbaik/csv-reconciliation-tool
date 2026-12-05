using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Runs a full reconciliation. For now it logs the settings and loads the matching rule;
/// the file processing is added in later steps.
/// </summary>
public class ReconciliationService : IReconciliationService
{
    private readonly ReconciliationOptions options;
    private readonly IMatchingRuleRepository matchingRuleRepository;
    private readonly ILogger<ReconciliationService> logger;

    public ReconciliationService(
        IOptions<ReconciliationOptions> options,
        IMatchingRuleRepository matchingRuleRepository,
        ILogger<ReconciliationService> logger)
    {
        this.options = options.Value; // the settings are validated here; invalid settings throw OptionsValidationException
        this.matchingRuleRepository = matchingRuleRepository;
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
    }
}
