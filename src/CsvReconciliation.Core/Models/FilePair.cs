namespace CsvReconciliation.Core.Models;

/// <summary>
/// A file of FolderA and a file of FolderB that are compared with each other.
/// By file name: FolderA/Orders.csv with FolderB/Orders.csv; when the file exists in only one folder,
/// the other path is null (a "missing file"). All against all: e.g. FolderA/Orders.csv with FolderB/Customers.csv.
/// </summary>
public record FilePair
{
    /// <summary>
    /// The name of the pair: the file name by file name (e.g. Orders.csv), or both names
    /// all against all (e.g. Orders-Customers.csv).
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
