using Microsoft.Extensions.Options;

namespace CsvReconciliation.Core.Configuration;

/// <summary>
/// Checks the settings before the tool starts working.
/// </summary>
public class ReconciliationOptionsValidator : IValidateOptions<ReconciliationOptions>
{
    public ValidateOptionsResult Validate(string? name, ReconciliationOptions options)
    {
        var errors = new List<string>();

        if (!Directory.Exists(options.FolderA))
        {
            errors.Add($"FolderA '{options.FolderA}' does not exist.");
        }

        if (!Directory.Exists(options.FolderB))
        {
            errors.Add($"FolderB '{options.FolderB}' does not exist.");
        }

        if (!File.Exists(options.RulesPath))
        {
            errors.Add($"Rules file '{options.RulesPath}' does not exist.");
        }

        if (options.DegreeOfParallelism < 1)
        {
            errors.Add("DegreeOfParallelism must be 1 or more.");
        }

        if (string.IsNullOrEmpty(options.Delimiter))
        {
            errors.Add("Delimiter must not be empty.");
        }

        if (options.LargeFileThresholdMb < 0)
        {
            errors.Add("LargeFileThresholdMb must be 0 or more.");
        }

        if (options.WorkerCount < 1)
        {
            errors.Add("WorkerCount must be 1 or more.");
        }

        // A number such as "5" converts to the enum without an error, so the value is checked here.
        if (!Enum.IsDefined(options.PairingMode))
        {
            errors.Add("PairingMode must be ByFileName or AllAgainstAll.");
        }

        if (errors.Count > 0)
        {
            return ValidateOptionsResult.Fail(errors);
        }

        return ValidateOptionsResult.Success;
    }
}
