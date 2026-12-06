namespace CsvReconciliation.Core.Configuration;

/// <summary>
/// The tool's input settings.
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
    /// Optional. How many file pairs are reconciled at the same time.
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

    /// <summary>
    /// Optional. A file pair with a file bigger than this, in megabytes, is split into WorkerCount parts
    /// that are compared in parallel, so the whole file is never loaded in memory.
    /// </summary>
    public int LargeFileThresholdMb { get; init; } = 100;

    /// <summary>
    /// Optional. Into how many parts a large file pair is split, and how many of its parts are compared at the same time.
    /// </summary>
    public int WorkerCount { get; init; } = 4;

    /// <summary>
    /// Optional. ByFileName (pairs the files with the same name) or AllAgainstAll (every file of FolderA with every file of FolderB).
    /// </summary>
    public PairingMode PairingMode { get; init; } = PairingMode.ByFileName;
}
