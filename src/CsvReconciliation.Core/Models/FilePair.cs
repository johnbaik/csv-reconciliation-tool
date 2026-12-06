namespace CsvReconciliation.Core.Models;

/// <summary>
/// A file of FolderA and the file with the same name in FolderB, e.g. FolderA/Orders.csv and FolderB/Orders.csv.
/// When the file exists in only one folder, the other path is null (a "missing file").
/// </summary>
public record FilePair
{
    /// <summary>
    /// The file name, e.g. Orders.csv.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The file in FolderA, or null when it is missing there.
    /// </summary>
    public string? PathA { get; init; }

    /// <summary>
    /// The file in FolderB, or null when it is missing there.
    /// </summary>
    public string? PathB { get; init; }
}
