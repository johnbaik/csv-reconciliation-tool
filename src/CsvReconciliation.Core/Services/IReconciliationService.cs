namespace CsvReconciliation.Core.Services;

/// <summary>
/// Entry point of the tool: reconciles every file pair of FolderA and FolderB.
/// </summary>
public interface IReconciliationService
{
    Task RunAsync();
}
