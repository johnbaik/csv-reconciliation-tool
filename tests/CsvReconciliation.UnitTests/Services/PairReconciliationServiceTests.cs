using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.UnitTests.Services;

[TestClass]
public class PairReconciliationServiceTests
{
    private string folder = string.Empty;
    private string outputFolder = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
        outputFolder = Path.Combine(folder, "output");
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void it_compares_a_small_pair_and_writes_its_output()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 100);
        var pair = Pair("InvoiceId,Amount\nINV-1,10\nINV-2,20\n", "InvoiceId,Amount\nINV-2,20\nINV-3,30\n");

        // ACT
        var summary = pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.AreEqual(1, summary.Counts.Matched);
        Assert.AreEqual(1, summary.Counts.OnlyInA);
        Assert.AreEqual(1, summary.Counts.OnlyInB);
        Assert.IsNull(summary.Error);

        var pairFolder = Path.Combine(outputFolder, "Orders");
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "matched.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "only-in-folderA.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "only-in-folderB.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "errors.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "reconcile-summary.json")));
    }

    [TestMethod]
    public void it_compares_a_large_pair_in_parts_with_the_same_result()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 0);
        var pair = Pair(
            "InvoiceId,Amount\nINV-1,10\nINV-2,20\nINV-3,30\nINV-4,40\nINV-5,50\nINV-6,60,extra\n",
            "InvoiceId,Amount\nINV-2,20\nINV-4,40\nINV-6,60\nINV-8,80\n");

        // ACT
        var summary = pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.AreEqual(5, summary.Counts.TotalA);
        Assert.AreEqual(4, summary.Counts.TotalB);
        Assert.AreEqual(2, summary.Counts.Matched);
        Assert.AreEqual(3, summary.Counts.OnlyInA);
        Assert.AreEqual(2, summary.Counts.OnlyInB);
        Assert.AreEqual(1, summary.Counts.MalformedRows);
    }

    [TestMethod]
    public void it_deletes_the_buckets_of_a_large_pair_when_it_finishes()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 0);
        var pair = Pair("InvoiceId\nINV-1\n", "InvoiceId\nINV-1\n");

        // ACT
        pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.IsFalse(Directory.Exists(Path.Combine(outputFolder, "Orders", "buckets")));
    }

    [TestMethod]
    public void it_uses_the_columns_of_both_files_in_the_output()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 100);
        var pair = Pair("InvoiceId,Amount\nINV-1,10\n", "InvoiceId,Currency\nINV-2,EUR\n");

        // ACT
        pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        var onlyInA = File.ReadAllText(Path.Combine(outputFolder, "Orders", "only-in-folderA.csv"));
        Assert.AreEqual("InvoiceId,Amount,Currency\r\nINV-1,10,\r\n", onlyInA);
    }

    [TestMethod]
    public void it_returns_the_error_when_a_file_cannot_be_read()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 100);
        var pair = new FilePair
        {
            Name = "Orders.csv",
            PathA = Path.Combine(folder, "deleted.csv"),
            PathB = WriteFile("b-orders.csv", "InvoiceId\nINV-1\n")
        };

        // ACT
        var summary = pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.IsNotNull(summary.Error);
        Assert.AreEqual(0, summary.Counts.Matched);
    }

    [TestMethod]
    public void it_skips_the_pair_when_a_rule_field_is_not_a_column_of_a_file()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 100);
        var pair = Pair("InvoiceId,Amount\nINV-1,10\n", "Invoice Id,Amount\nINV-1,10\n");

        // ACT
        var summary = pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.IsNotNull(summary.Error);
        StringAssert.StartsWith(summary.Error, "InvoiceId is not a column of");
        StringAssert.EndsWith(summary.Error, "b-orders.csv");
        Assert.AreEqual(0, summary.Counts.TotalA);
        Assert.IsFalse(Directory.Exists(Path.Combine(outputFolder, "Orders")));
    }

    [TestMethod]
    public void it_skips_the_pair_when_one_field_of_a_composite_rule_is_missing()
    {
        // ARRANGE
        var pairService = CreateService(largeFileThresholdMb: 100);
        var pair = Pair("FirstName,LastName\nJohn,Smith\n", "FirstName,Surname\nJohn,Smith\n");

        // ACT
        var summary = pairService.Reconcile(pair, Rule("FirstName", "LastName"));

        // ASSERT
        Assert.IsNotNull(summary.Error);
        StringAssert.StartsWith(summary.Error, "LastName is not a column of");
    }

    private PairReconciliationService CreateService(int largeFileThresholdMb)
    {
        var options = Options.Create(new ReconciliationOptions
        {
            OutputFolder = outputFolder,
            LargeFileThresholdMb = largeFileThresholdMb,
            WorkerCount = 4
        });

        var csvFileRepository = new CsvFileRepository(options);
        var keyService = new RowKeyService();

        return new PairReconciliationService(
            options,
            csvFileRepository,
            new JsonSummaryRepository(),
            new PartitionService(csvFileRepository, keyService, NullLogger<PartitionService>.Instance),
            new RowComparisonService(csvFileRepository, keyService, NullLogger<RowComparisonService>.Instance),
            NullLogger<PairReconciliationService>.Instance);
    }

    private FilePair Pair(string contentA, string contentB)
    {
        return new FilePair
        {
            Name = "Orders.csv",
            PathA = WriteFile("a-orders.csv", contentA),
            PathB = WriteFile("b-orders.csv", contentB)
        };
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
