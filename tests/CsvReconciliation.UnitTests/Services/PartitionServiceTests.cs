using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.UnitTests.Services;

[TestClass]
public class PartitionServiceTests
{
    private const int BucketCount = 4;

    private string folder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void it_puts_rows_with_the_same_key_in_buckets_with_the_same_number_in_both_files()
    {
        // ARRANGE
        var repository = CreateRepository(hasHeader: true);
        var partitionService = CreatePartitionService(repository);
        var fileA = WriteFile("a.csv", "InvoiceId\nINV-1\nINV-2\nINV-3\nINV-4\nINV-5\nINV-6\n");
        var fileB = WriteFile("b.csv", "InvoiceId\ninv-6\n INV-5 \nINV-4\nINV-3\nINV-2\nINV-1\n");
        var rule = Rule("InvoiceId");

        // ACT
        PartitionResult resultA;
        PartitionResult resultB;
        using (var writers = CreateWriters(repository))
        {
            resultA = partitionService.Split(fileA, PairOutputWriters.SideA, rule, BucketCount, Path.Combine(folder, "buckets"), writers);
            resultB = partitionService.Split(fileB, PairOutputWriters.SideB, rule, BucketCount, Path.Combine(folder, "buckets"), writers);
        }

        // ASSERT
        var keyService = new RowKeyService();
        var bucketsA = KeysByBucket(repository, keyService, resultA, rule);
        var bucketsB = KeysByBucket(repository, keyService, resultB, rule);

        Assert.HasCount(BucketCount, resultA.BucketPaths);
        for (var i = 0; i < BucketCount; i++)
        {
            CollectionAssert.AreEquivalent(bucketsA[i], bucketsB[i], $"Bucket {i + 1} has different keys in A and B.");
        }
    }

    [TestMethod]
    public void it_keeps_every_valid_row_and_writes_malformed_rows_to_errors()
    {
        // ARRANGE
        var repository = CreateRepository(hasHeader: true);
        var partitionService = CreatePartitionService(repository);
        var file = WriteFile("a.csv", "InvoiceId,Amount\nINV-1,10\nINV-2,20,extra\nINV-3,30\nINV-4,40\n");

        // ACT
        PartitionResult result;
        using (var writers = CreateWriters(repository))
        {
            result = partitionService.Split(file, PairOutputWriters.SideA, Rule("InvoiceId"), BucketCount, Path.Combine(folder, "buckets"), writers);
        }

        // ASSERT
        var rowsInBuckets = 0;
        foreach (var bucketPath in result.BucketPaths)
        {
            rowsInBuckets += repository.ReadRows(bucketPath).Count();
        }

        Assert.AreEqual(3, rowsInBuckets);
        Assert.AreEqual(1, result.MalformedRows);
        StringAssert.Contains(File.ReadAllText(Path.Combine(folder, "errors.csv")), "INV-2,20,extra");
    }

    [TestMethod]
    public void it_writes_the_buckets_without_a_header_when_the_files_have_none()
    {
        // ARRANGE
        var repository = CreateRepository(hasHeader: false);
        var partitionService = CreatePartitionService(repository);
        var file = WriteFile("a.csv", "INV-1,10\nINV-2,20\nINV-3,30\n");

        // ACT
        PartitionResult result;
        using (var writers = CreateWriters(repository))
        {
            result = partitionService.Split(file, PairOutputWriters.SideA, Rule("Column1"), BucketCount, Path.Combine(folder, "buckets"), writers);
        }

        // ASSERT
        var rowsInBuckets = 0;
        foreach (var bucketPath in result.BucketPaths)
        {
            rowsInBuckets += repository.ReadRows(bucketPath).Count();
        }

        Assert.AreEqual(3, rowsInBuckets);
    }

    /// <summary>
    /// For each bucket, the keys of the rows in it.
    /// </summary>
    private static List<List<string>> KeysByBucket(CsvFileRepository repository, RowKeyService keyService, PartitionResult result, MatchingRule rule)
    {
        var keysByBucket = new List<List<string>>();

        foreach (var bucketPath in result.BucketPaths)
        {
            var keys = new List<string>();
            foreach (var row in repository.ReadRows(bucketPath))
            {
                keys.Add(keyService.BuildKey(row.Values, rule));
            }

            keysByBucket.Add(keys);
        }

        return keysByBucket;
    }

    private PairOutputWriters CreateWriters(CsvFileRepository repository)
    {
        var columns = new List<string> { "InvoiceId" };

        return new PairOutputWriters(
            repository.CreateOutputWriter(Path.Combine(folder, "matched.csv"), columns),
            repository.CreateOutputWriter(Path.Combine(folder, "only-in-folderA.csv"), columns),
            repository.CreateOutputWriter(Path.Combine(folder, "only-in-folderB.csv"), columns),
            repository.CreateOutputWriter(Path.Combine(folder, "errors.csv"), PairOutputWriters.ErrorColumns()));
    }

    private static CsvFileRepository CreateRepository(bool hasHeader)
    {
        return new CsvFileRepository(Options.Create(new ReconciliationOptions { HasHeader = hasHeader }));
    }

    private static PartitionService CreatePartitionService(CsvFileRepository repository)
    {
        return new PartitionService(repository, new RowKeyService(), NullLogger<PartitionService>.Instance);
    }

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }

    private static MatchingRule Rule(params string[] fields)
    {
        return new MatchingRule { MatchingFields = fields.ToList(), CaseSensitive = false, Trim = true };
    }
}
