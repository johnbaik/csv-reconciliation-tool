using System.Text.Json;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Tests.Services;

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
    public async Task it_reconciles_every_pair_and_writes_the_global_summary()
    {
        // ARRANGE
        WriteFile("A/Orders.csv", "InvoiceId\nINV-1\nINV-2\n");
        WriteFile("B/Orders.csv", "InvoiceId\nINV-1\n");
        WriteFile("A/Customers.csv", "InvoiceId\nC-1\n");
        WriteFile("B/Customers.csv", "InvoiceId\nC-1\nC-2\n");
        WriteFile("A/Refunds.csv", "InvoiceId\nR-1\n");
        WriteFile("rules.json", """{ "matchingFields": ["InvoiceId"] }""");

        var service = CreateService();

        // ACT
        await service.RunAsync();

        // ASSERT
        using var summary = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "output", "global-summary.json")));
        var root = summary.RootElement;

        Assert.AreEqual("ByFileName", root.GetProperty("pairingMode").GetString());
        Assert.AreEqual(3, root.GetProperty("totalA").GetInt32());
        Assert.AreEqual(3, root.GetProperty("totalB").GetInt32());
        Assert.AreEqual(2, root.GetProperty("matched").GetInt32());
        Assert.AreEqual(1, root.GetProperty("onlyInA").GetInt32());
        Assert.AreEqual(1, root.GetProperty("onlyInB").GetInt32());
        Assert.AreEqual(2, root.GetProperty("files").GetArrayLength());
        Assert.AreEqual("Refunds.csv", root.GetProperty("missingFiles")[0].GetProperty("fileName").GetString());
        Assert.AreEqual("FolderB", root.GetProperty("missingFiles")[0].GetProperty("missingIn").GetString());
    }

    private ReconciliationService CreateService()
    {
        var options = Options.Create(new ReconciliationOptions
        {
            FolderA = Path.Combine(folder, "A"),
            FolderB = Path.Combine(folder, "B"),
            RulesPath = Path.Combine(folder, "rules.json"),
            OutputFolder = Path.Combine(folder, "output"),
            DegreeOfParallelism = 2
        });

        var csvFileRepository = new CsvFileRepository(options);
        var summaryRepository = new JsonSummaryRepository();
        var comparisonService = new RowComparisonService(csvFileRepository, new RowKeyService(), NullLogger<RowComparisonService>.Instance);
        var pairService = new PairReconciliationService(options, csvFileRepository, summaryRepository, comparisonService, NullLogger<PairReconciliationService>.Instance);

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
