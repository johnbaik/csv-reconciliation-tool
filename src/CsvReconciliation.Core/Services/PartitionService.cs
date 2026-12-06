using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Splits a large file into bucket files by row key (hash partitioning).
/// </summary>
public class PartitionService : IPartitionService
{
    private readonly ICsvFileRepository csvFileRepository;
    private readonly IRowKeyService keyService;
    private readonly ILogger<PartitionService> logger;

    public PartitionService(ICsvFileRepository csvFileRepository, IRowKeyService keyService, ILogger<PartitionService> logger)
    {
        this.csvFileRepository = csvFileRepository;
        this.keyService = keyService;
        this.logger = logger;
    }

    public PartitionResult Split(string path, string side, MatchingRule rule, int bucketCount, string bucketFolder, PairOutputWriters writers)
    {
        var columns = csvFileRepository.ReadColumns(path);
        var bucketPaths = new List<string>();
        var bucketWriters = new List<CsvFileWriter>();

        try
        {
            // One bucket file per bucket, e.g. A-bucket-1.csv ... A-bucket-4.csv, with the columns of the file.
            for (var i = 1; i <= bucketCount; i++)
            {
                var bucketPath = Path.Combine(bucketFolder, $"{side}-bucket-{i}.csv");
                bucketPaths.Add(bucketPath);
                bucketWriters.Add(csvFileRepository.CreateBucketWriter(bucketPath, columns));
            }

            var malformedRows = 0;

            foreach (var row in csvFileRepository.ReadRows(path))
            {
                if (row.Error != null)
                {
                    logger.LogWarning("Malformed row {RowNumber} in {File}: {Error}", row.RowNumber, path, row.Error);
                    writers.WriteMalformedRow(side, row);
                    malformedRows++;
                    continue;
                }

                var key = keyService.BuildKey(row.Values, rule);
                bucketWriters[GetBucketIndex(key, bucketCount)].WriteRow(row.Values);
            }

            return new PartitionResult { BucketPaths = bucketPaths, MalformedRows = malformedRows };
        }
        finally
        {
            foreach (var bucketWriter in bucketWriters)
            {
                bucketWriter.Dispose();
            }
        }
    }

    /// <summary>
    /// The same key always gives the same bucket, so the matching rows of A and B land in buckets with the same number.
    /// string.GetHashCode gives the same number for the same text while the program runs (it changes between runs,
    /// which does not matter: both files of a pair are split in the same run and the buckets are deleted after it).
    /// </summary>
    private static int GetBucketIndex(string key, int bucketCount)
    {
        var hash = key.GetHashCode() & int.MaxValue; // clears the sign bit, so the number is never negative
        return hash % bucketCount;
    }
}
