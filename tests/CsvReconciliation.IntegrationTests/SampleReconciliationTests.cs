using System.Text.RegularExpressions;
using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.IntegrationTests;

/// <summary>
/// Runs the whole tool on the sample folders (5 files in each folder) and compares every output file
/// with the expected one in samples/[set]/expected (by file name) or samples/[set]/expected-all-against-all.
/// </summary>
[TestClass]
public class SampleReconciliationTests
{
    private static readonly string samplesFolder = Path.Combine(AppContext.BaseDirectory, "samples");

    private string outputFolder = string.Empty;

    [TestInitialize]
    public void CreateOutputFolder()
    {
        outputFolder = Directory.CreateTempSubdirectory().FullName;
    }

    [TestCleanup]
    public void DeleteOutputFolder()
    {
        Directory.Delete(outputFolder, recursive: true);
    }

    [TestMethod]
    [DataRow("invoices", "rules-invoice.json", PairingMode.ByFileName, "expected")]
    [DataRow("customers", "rules-name.json", PairingMode.ByFileName, "expected")]
    [DataRow("customers", "rules-name.json", PairingMode.AllAgainstAll, "expected-all-against-all")]
    public async Task it_produces_the_expected_output_for_the_sample_folders(
        string sampleSet,
        string rulesFile,
        PairingMode pairingMode,
        string expectedFolderName)
    {
        // ARRANGE
        var sampleFolder = Path.Combine(samplesFolder, sampleSet);
        var expectedFolder = Path.Combine(sampleFolder, expectedFolderName);
        var service = CreateService(sampleFolder, Path.Combine(samplesFolder, rulesFile), pairingMode);

        // ACT
        await service.RunAsync();

        // ASSERT
        CollectionAssert.AreEqual(ListFiles(expectedFolder), ListFiles(outputFolder));

        foreach (var file in ListFiles(expectedFolder))
        {
            var expected = Normalize(File.ReadAllText(Path.Combine(expectedFolder, file)));
            var actual = Normalize(File.ReadAllText(Path.Combine(outputFolder, file)));

            Assert.AreEqual(expected, actual, $"The output file {file} is different.");
        }
    }

    private ReconciliationService CreateService(string sampleFolder, string rulesPath, PairingMode pairingMode)
    {
        var options = Options.Create(new ReconciliationOptions
        {
            FolderA = Path.Combine(sampleFolder, "FolderA"),
            FolderB = Path.Combine(sampleFolder, "FolderB"),
            RulesPath = rulesPath,
            OutputFolder = outputFolder,
            DegreeOfParallelism = 4,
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

    /// <summary>
    /// The files of a folder and its sub folders, as sorted relative paths, e.g. "January/matched.csv".
    /// </summary>
    private static List<string> ListFiles(string folder)
    {
        var files = new List<string>();

        foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
        {
            files.Add(Path.GetRelativePath(folder, path));
        }

        files.Sort();
        return files;
    }

    /// <summary>
    /// The processing time changes on every run and line endings can change in git, so both are ignored.
    /// </summary>
    private static string Normalize(string content)
    {
        var withoutTimes = Regex.Replace(content, "\"processingTimeMs\": \\d+", "\"processingTimeMs\": 0");
        return withoutTimes.ReplaceLineEndings("\n");
    }
}
