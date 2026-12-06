using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;

namespace CsvReconciliation.Cli;

internal class Program
{
    public static async Task<int> Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        AddLogging(builder.Services);

        // Options: filled from the command line, e.g. --FolderA ./a --FolderB ./b --RulesPath rules.json
        builder.Services.AddOptions<ReconciliationOptions>().Bind(builder.Configuration);
        builder.Services.AddSingleton<IValidateOptions<ReconciliationOptions>, ReconciliationOptionsValidator>();

        // Repositories.
        builder.Services.AddSingleton<IMatchingRuleRepository, JsonMatchingRuleRepository>();
        builder.Services.AddSingleton<ICsvFileRepository, CsvFileRepository>();
        builder.Services.AddSingleton<ISummaryRepository, JsonSummaryRepository>();

        // Services.
        builder.Services.AddSingleton<IRowKeyService, RowKeyService>();
        builder.Services.AddSingleton<IFilePairingService, FilePairingService>();
        builder.Services.AddSingleton<IRowComparisonService, RowComparisonService>();
        builder.Services.AddSingleton<IPartitionService, PartitionService>();
        builder.Services.AddSingleton<IPairReconciliationService, PairReconciliationService>();
        builder.Services.AddSingleton<IReconciliationService, ReconciliationService>();

        using var host = builder.Build();

        var logger = host.Services.GetRequiredService<ILogger<Program>>();

        try
        {
            var reconciliation = host.Services.GetRequiredService<IReconciliationService>();
            await reconciliation.RunAsync();
            return 0;
        }
        catch (OptionsValidationException ex)
        {
            foreach (string failure in ex.Failures)
            {
                logger.LogError("Invalid setting: {Failure}", failure);
            }

            return 1;
        }
        catch (InvalidDataException ex)
        {
            logger.LogError("{Error}", ex.Message);
            return 1;
        }
        catch (InvalidOperationException ex) when (ex.InnerException is FormatException || ex.InnerException is ArgumentException)
        {
            // A setting value that cannot be converted to its type, e.g. --PairingMode Foo or --WorkerCount abc.
            // The configuration binder throws this before the settings are validated.
            logger.LogError("Invalid setting: {Error}", ex.Message);
            return 1;
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Reconciliation failed.");
            return 1;
        }
    }

    /// <summary>
    /// Writes the logs to the console and to "logs/reconciliation.log".
    /// </summary>
    private static void AddLogging(IServiceCollection services)
    {
        services.AddSerilog((serviceProvider, configuration) =>
        {
            var logsFolder = Path.Combine(serviceProvider.GetRequiredService<IHostEnvironment>().ContentRootPath, "logs");

            configuration
                .MinimumLevel.Information()
                .WriteTo.Console()
                .WriteTo.File(Path.Combine(logsFolder, "reconciliation.log"));
        });
    }
}
