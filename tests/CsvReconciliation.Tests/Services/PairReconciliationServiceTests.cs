using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Tests.Services;

[TestClass]
public class PairReconciliationServiceTests
{
    private string folder = string.Empty;
    private string outputFolder = string.Empty;
    private PairReconciliationService pairService = null!;

    [TestInitialize]
    public void CreateFolderAndService()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
        outputFolder = Path.Combine(folder, "output");

        var options = Options.Create(new ReconciliationOptions { OutputFolder = outputFolder });
        var csvFileRepository = new CsvFileRepository(options);
        var comparisonService = new RowComparisonService(csvFileRepository, new RowKeyService(), NullLogger<RowComparisonService>.Instance);

        pairService = new PairReconciliationService(
            options,
            csvFileRepository,
            new JsonSummaryRepository(),
            comparisonService,
            NullLogger<PairReconciliationService>.Instance);
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void it_writes_the_output_files_and_the_summary_in_the_folder_of_the_pair()
    {
        // ARRANGE
        var pair = new FilePair
        {
            Name = "Orders.csv",
            PathA = WriteFile("a-orders.csv", "InvoiceId,Amount\nINV-1,10\nINV-2,20\n"),
            PathB = WriteFile("b-orders.csv", "InvoiceId,Amount\nINV-2,20\nINV-3,30\n")
        };

        // ACT
        var summary = pairService.Reconcile(pair, Rule("InvoiceId"));

        // ASSERT
        Assert.AreEqual("Orders.csv", summary.FileName);
        Assert.AreEqual(1, summary.Matched);
        Assert.AreEqual(1, summary.OnlyInA);
        Assert.AreEqual(1, summary.OnlyInB);
        Assert.IsNull(summary.Error);

        var pairFolder = Path.Combine(outputFolder, "Orders");
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "matched.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "only-in-folderA.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "only-in-folderB.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "errors.csv")));
        Assert.IsTrue(File.Exists(Path.Combine(pairFolder, "reconcile-summary.json")));
    }

    [TestMethod]
    public void it_uses_the_columns_of_both_files_in_the_output()
    {
        // ARRANGE
        var pair = new FilePair
        {
            Name = "Orders.csv",
            PathA = WriteFile("a-orders.csv", "InvoiceId,Amount\nINV-1,10\n"),
            PathB = WriteFile("b-orders.csv", "InvoiceId,Currency\nINV-2,EUR\n")
        };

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
        Assert.AreEqual(0, summary.Matched);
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
