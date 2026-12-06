namespace CsvReconciliation.Core.Configuration;

/// <summary>
/// How the files of FolderA are paired with the files of FolderB.
/// </summary>
public enum PairingMode
{
    /// <summary>
    /// Files with the same name are compared, e.g. FolderA/Orders.csv with FolderB/Orders.csv.
    /// </summary>
    ByFileName,

    /// <summary>
    /// Every file of FolderA is compared with every file of FolderB.
    /// </summary>
    AllAgainstAll
}
