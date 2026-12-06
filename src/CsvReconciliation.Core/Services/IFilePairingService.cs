using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Decides which file of FolderA is compared with which file of FolderB.
/// </summary>
public interface IFilePairingService
{
    /// <summary>
    /// Pairs the files that have the same name. A file that exists in only one folder
    /// is returned as a pair with the other path null (a "missing file").
    /// </summary>
    List<FilePair> PairByFileName(List<string> filesA, List<string> filesB);

    /// <summary>
    /// Pairs every file of FolderA with every file of FolderB. The pair is named after both files,
    /// e.g. Orders-Customers.csv. There are no missing files in this mode.
    /// </summary>
    List<FilePair> PairAllAgainstAll(List<string> filesA, List<string> filesB);
}
