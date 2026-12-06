using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Pairs the files of FolderA and FolderB by file name, e.g. FolderA/Orders.csv with FolderB/Orders.csv.
/// </summary>
public class FilePairingService : IFilePairingService
{
    public List<FilePair> PairByFileName(List<string> filesA, List<string> filesB)
    {
        var pairs = new List<FilePair>();

        // Every file of FolderA, with the file of the same name in FolderB (or null when there is none).
        foreach (var pathA in filesA)
        {
            var name = Path.GetFileName(pathA);
            var pathB = FindByFileName(filesB, name);

            pairs.Add(new FilePair { Name = name, PathA = pathA, PathB = pathB });
        }

        // The files that exist only in FolderB.
        foreach (var pathB in filesB)
        {
            var name = Path.GetFileName(pathB);

            if (FindByFileName(filesA, name) == null)
            {
                pairs.Add(new FilePair { Name = name, PathA = null, PathB = pathB });
            }
        }

        return pairs;
    }

    private static string? FindByFileName(List<string> files, string name)
    {
        foreach (var path in files)
        {
            if (Path.GetFileName(path) == name)
            {
                return path;
            }
        }

        return null;
    }
}
