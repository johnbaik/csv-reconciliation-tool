namespace CsvReconciliation.Core.Models;

/// <summary>
/// The result of splitting one large file into buckets.
/// </summary>
public record PartitionResult
{
    /// <summary>
    /// The bucket files, in bucket order: BucketPaths[0] is bucket 1.
    /// </summary>
    public List<string> BucketPaths { get; init; } = new List<string>();

    /// <summary>
    /// Number of malformed rows. They are written to errors.csv and not to any bucket.
    /// </summary>
    public int MalformedRows { get; init; }
}
