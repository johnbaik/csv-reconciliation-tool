namespace CsvReconciliation.Core.Configuration;

/// <summary>
/// The tool's input settings, as listed in the assignment ("1. Input").
/// Filled from the command line, e.g. --FolderA ./a --FolderB ./b --RulesPath rules.json
/// </summary>
public record ReconciliationOptions
{
    /// <summary>
    /// Required. Folder with the first 5 CSV files.
    /// </summary>
    public string FolderA { get; init; } = string.Empty;

    /// <summary>
    /// Required. Folder with the second 5 CSV files.
    /// </summary>
    public string FolderB { get; init; } = string.Empty;

    /// <summary>
    /// Required. JSON file with the matching rule.
    /// </summary>
    public string RulesPath { get; init; } = string.Empty;

    /// <summary>
    /// Optional. Folder where the reports and the log file are written.
    /// </summary>
    public string OutputFolder { get; init; } = "output";

    /// <summary>
    /// Optional. How many threads may work at the same time.
    /// </summary>
    public int DegreeOfParallelism { get; init; } = Environment.ProcessorCount;

    /// <summary>
    /// Optional. The character between columns in the CSV files.
    /// </summary>
    public string Delimiter { get; init; } = ",";

    /// <summary>
    /// Optional. True when the first line of each CSV file holds the column names.
    /// </summary>
    public bool HasHeader { get; init; } = true;
}
