namespace CsvReconciliation.Core.Models;

/// <summary>
/// A file that exists in one folder but not in the other.
/// </summary>
public record MissingFile
{
    /// <summary>
    /// The file name, e.g. Refunds.csv.
    /// </summary>
    public string FileName { get; init; } = string.Empty;

    /// <summary>
    /// The folder the file is missing from: FolderA or FolderB.
    /// </summary>
    public string MissingIn { get; init; } = string.Empty;
}
