using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Splits a large file into smaller bucket files by row key, so the buckets can be compared one at a time
/// and in parallel, without loading the whole file in memory.
/// </summary>
public interface IPartitionService
{
    /// <summary>
    /// Reads the file one row at a time and writes each row to one of bucketCount bucket files in bucketFolder.
    /// A row always goes to the bucket with the same number as every other row with the same key, in both files
    /// of the pair, so bucket 1 of A only needs to be compared with bucket 1 of B.
    /// Malformed rows are written to errors.csv.
    /// </summary>
    /// <param name="side">PairOutputWriters.SideA or SideB: the file being split.</param>
    PartitionResult Split(string path, string side, MatchingRule rule, int bucketCount, string bucketFolder, PairOutputWriters writers);
}
