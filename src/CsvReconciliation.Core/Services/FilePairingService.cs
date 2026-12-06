using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Pairs the files of FolderA and FolderB, by file name or every file against every file.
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

    public List<FilePair> PairAllAgainstAll(List<string> filesA, List<string> filesB)
    {
        var pairs = new List<FilePair>();

        // Every file of FolderA with every file of FolderB. The pair is named after both files, e.g. Orders-Customers.csv.
        foreach (var pathA in filesA)
        {
            foreach (var pathB in filesB)
            {
                var name = $"{Path.GetFileNameWithoutExtension(pathA)}-{Path.GetFileNameWithoutExtension(pathB)}.csv";
                pairs.Add(new FilePair { Name = name, PathA = pathA, PathB = pathB });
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
