using CsvReconciliation.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Runs a full reconciliation. For now it only logs the settings; the real work is added in later steps.
/// </summary>
public class ReconciliationService : IReconciliationService
{
    private readonly ReconciliationOptions options;
    private readonly ILogger<ReconciliationService> logger;

    public ReconciliationService(IOptions<ReconciliationOptions> options, ILogger<ReconciliationService> logger)
    {
        this.options = options.Value; // the settings are validated here; invalid settings throw OptionsValidationException
        this.logger = logger;
    }

    public Task RunAsync()
    {
        logger.LogInformation(
            "Starting reconciliation. FolderA={FolderA}, FolderB={FolderB}, Rules={RulesPath}, Output={OutputFolder}, DegreeOfParallelism={DegreeOfParallelism}",
            options.FolderA, options.FolderB, options.RulesPath, options.OutputFolder, options.DegreeOfParallelism);

        return Task.CompletedTask;
    }
}
