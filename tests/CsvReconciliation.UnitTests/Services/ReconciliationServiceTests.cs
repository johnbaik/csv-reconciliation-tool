using System.Text.Json;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.UnitTests.Services;

[TestClass]
public class ReconciliationServiceTests
{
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
    [DataRow(100, DisplayName = "small files: one unit per pair")]
    [DataRow(0, DisplayName = "large files: every pair split into buckets")]
    public async Task it_reconciles_every_pair_and_writes_the_global_summary(int largeFileThresholdMb)
    {
        // ARRANGE
        WriteFile("A/Orders.csv", "InvoiceId\nINV-1\nINV-2\n");
        WriteFile("B/Orders.csv", "InvoiceId\nINV-1\n");
        WriteFile("A/Customers.csv", "InvoiceId\nC-1\n");
        WriteFile("B/Customers.csv", "InvoiceId\nC-1\nC-2\n");
        WriteFile("A/Refunds.csv", "InvoiceId\nR-1\n");
        WriteFile("rules.json", """{ "matchingFields": ["InvoiceId"] }""");

        var service = CreateService(largeFileThresholdMb, "output");

        // ACT
        await service.RunAsync();

        // ASSERT
        using var summary = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "output", "global-summary.json")));
        var root = summary.RootElement;

        Assert.AreEqual("ByFileName", root.GetProperty("pairingMode").GetString());
        Assert.AreEqual(3, root.GetProperty("totals").GetProperty("totalA").GetInt32());
        Assert.AreEqual(3, root.GetProperty("totals").GetProperty("totalB").GetInt32());
        Assert.AreEqual(2, root.GetProperty("totals").GetProperty("matched").GetInt32());
        Assert.AreEqual(1, root.GetProperty("totals").GetProperty("onlyInA").GetInt32());
        Assert.AreEqual(1, root.GetProperty("totals").GetProperty("onlyInB").GetInt32());
        Assert.AreEqual(2, root.GetProperty("files").GetArrayLength());
        Assert.AreEqual("Refunds.csv", root.GetProperty("missingFiles")[0].GetProperty("fileName").GetString());
        Assert.AreEqual("FolderB", root.GetProperty("missingFiles")[0].GetProperty("missingIn").GetString());
    }

    [TestMethod]
    public async Task it_writes_the_same_rows_when_the_files_are_split_into_buckets()
    {
        // ARRANGE
        var rowsA = new List<string> { "InvoiceId,Amount" };
        var rowsB = new List<string> { "InvoiceId,Amount" };
        for (var i = 0; i < 500; i++)
        {
            if (i % 3 != 0)
            {
                rowsA.Add($"INV-{i},{i}");
            }

            if (i % 5 != 0)
            {
                rowsB.Add($"inv-{i},{i}");
            }
        }
        WriteFile("A/Orders.csv", string.Join("\n", rowsA));
        WriteFile("B/Orders.csv", string.Join("\n", rowsB));
        WriteFile("rules.json", """{ "matchingFields": ["InvoiceId"] }""");

        // ACT
        await CreateService(largeFileThresholdMb: 100, "small").RunAsync();
        await CreateService(largeFileThresholdMb: 0, "large").RunAsync();

        // ASSERT
        // The parts of a large pair write at the same time, so only the order of the rows can differ.
        foreach (var file in new[] { "matched.csv", "only-in-folderA.csv", "only-in-folderB.csv" })
        {
            CollectionAssert.AreEquivalent(
                File.ReadAllLines(Path.Combine(folder, "small", "Orders", file)),
                File.ReadAllLines(Path.Combine(folder, "large", "Orders", file)),
                $"{file} is different.");
        }
    }

    [TestMethod]
    public async Task it_compares_every_file_with_every_file_when_pairing_all_against_all()
    {
        // ARRANGE
        WriteFile("A/Orders.csv", "InvoiceId\nINV-1\nINV-2\n");
        WriteFile("A/Refunds.csv", "InvoiceId\nINV-2\n");
        WriteFile("B/Orders.csv", "InvoiceId\nINV-1\n");
        WriteFile("B/Payments.csv", "InvoiceId\nINV-2\n");
        WriteFile("rules.json", """{ "matchingFields": ["InvoiceId"] }""");

        var service = CreateService(largeFileThresholdMb: 100, "output", PairingMode.AllAgainstAll);

        // ACT
        await service.RunAsync();

        // ASSERT
        CollectionAssert.AreEquivalent(
            new[] { "Orders-Orders", "Orders-Payments", "Refunds-Orders", "Refunds-Payments" },
            Directory.GetDirectories(Path.Combine(folder, "output")).Select(Path.GetFileName).ToList());

        using var summary = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "output", "global-summary.json")));
        var root = summary.RootElement;

        Assert.AreEqual("AllAgainstAll", root.GetProperty("pairingMode").GetString());
        Assert.AreEqual(4, root.GetProperty("files").GetArrayLength());
        Assert.AreEqual(0, root.GetProperty("missingFiles").GetArrayLength());
    }

    [TestMethod]
    public async Task it_skips_the_pairs_whose_files_do_not_have_the_rule_fields()
    {
        // ARRANGE
        WriteFile("A/Orders.csv", "InvoiceId\nINV-1\n");
        WriteFile("B/Orders.csv", "InvoiceId\nINV-1\n");
        WriteFile("B/Customers.csv", "FirstName,LastName\nJohn,Smith\n");
        WriteFile("rules.json", """{ "matchingFields": ["InvoiceId"] }""");

        var service = CreateService(largeFileThresholdMb: 100, "output", PairingMode.AllAgainstAll);

        // ACT
        await service.RunAsync();

        // ASSERT
        CollectionAssert.AreEquivalent(
            new[] { "Orders-Orders" },
            Directory.GetDirectories(Path.Combine(folder, "output")).Select(Path.GetFileName).ToList());

        using var summary = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "output", "global-summary.json")));
        var files = summary.RootElement.GetProperty("files");

        Assert.AreEqual(2, files.GetArrayLength());
        Assert.AreEqual("Orders-Customers.csv", files[0].GetProperty("fileName").GetString());
        StringAssert.StartsWith(files[0].GetProperty("error").GetString(), "InvoiceId is not a column of");
        Assert.AreEqual(1, summary.RootElement.GetProperty("totals").GetProperty("matched").GetInt32());
    }

    private ReconciliationService CreateService(int largeFileThresholdMb, string outputFolderName, PairingMode pairingMode = PairingMode.ByFileName)
    {
        var options = Options.Create(new ReconciliationOptions
        {
            FolderA = Path.Combine(folder, "A"),
            FolderB = Path.Combine(folder, "B"),
            RulesPath = Path.Combine(folder, "rules.json"),
            OutputFolder = Path.Combine(folder, outputFolderName),
            DegreeOfParallelism = 2,
            LargeFileThresholdMb = largeFileThresholdMb,
            WorkerCount = 4,
            PairingMode = pairingMode
        });

        var csvFileRepository = new CsvFileRepository(options);
        var summaryRepository = new JsonSummaryRepository();
        var keyService = new RowKeyService();
        var pairService = new PairReconciliationService(
            options,
            csvFileRepository,
            summaryRepository,
            new PartitionService(csvFileRepository, keyService, NullLogger<PartitionService>.Instance),
            new RowComparisonService(csvFileRepository, keyService, NullLogger<RowComparisonService>.Instance),
            NullLogger<PairReconciliationService>.Instance);

        return new ReconciliationService(
            options,
            new JsonMatchingRuleRepository(),
            csvFileRepository,
            summaryRepository,
            new FilePairingService(),
            pairService,
            NullLogger<ReconciliationService>.Instance);
    }

    private void WriteFile(string relativePath, string content)
    {
        var path = Path.Combine(folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
