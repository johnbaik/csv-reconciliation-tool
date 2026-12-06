using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Repositories;
using CsvReconciliation.Core.Services;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Tests.Services;

[TestClass]
public class RowComparisonServiceTests
{
    private string folder = string.Empty;
    private CsvFileRepository repository = null!;
    private RowComparisonService comparisonService = null!;

    [TestInitialize]
    public void CreateFolderAndService()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
        repository = new CsvFileRepository(Options.Create(new ReconciliationOptions()));
        comparisonService = new RowComparisonService(repository, new RowKeyService());
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void it_splits_the_rows_into_matched_only_in_a_and_only_in_b()
    {
        // ARRANGE
        var fileA = WriteFile("a.csv", "InvoiceId,Amount\nINV-1,10\nINV-2,20\n");
        var fileB = WriteFile("b.csv", "InvoiceId,Amount\nINV-2,20\nINV-3,30\n");

        // ACT
        var result = Compare(fileA, fileB, Rule("InvoiceId"), new List<string> { "InvoiceId", "Amount" });

        // ASSERT
        Assert.AreEqual(2, result.TotalA);
        Assert.AreEqual(2, result.TotalB);
        Assert.AreEqual(1, result.Matched);
        Assert.AreEqual(1, result.OnlyInA);
        Assert.AreEqual(1, result.OnlyInB);
        Assert.AreEqual("A.InvoiceId,A.Amount,B.InvoiceId,B.Amount\r\nINV-2,20,INV-2,20\r\n", ReadOutput("matched.csv"));
        Assert.AreEqual("InvoiceId,Amount\r\nINV-1,10\r\n", ReadOutput("only-in-folderA.csv"));
        Assert.AreEqual("InvoiceId,Amount\r\nINV-3,30\r\n", ReadOutput("only-in-folderB.csv"));
    }

    [TestMethod]
    public void it_matches_a_composite_key_ignoring_case_and_spaces()
    {
        // ARRANGE
        var fileA = WriteFile("a.csv", "FirstName,LastName\n john ,Smith\n");
        var fileB = WriteFile("b.csv", "FirstName,LastName\nJOHN,smith\n");

        // ACT
        var result = Compare(fileA, fileB, Rule("FirstName", "LastName"), new List<string> { "FirstName", "LastName" });

        // ASSERT
        Assert.AreEqual(1, result.Matched);
        Assert.AreEqual(0, result.OnlyInA);
        Assert.AreEqual(0, result.OnlyInB);
    }

    [TestMethod]
    public void it_matches_duplicate_keys_one_to_one()
    {
        // ARRANGE
        var fileA = WriteFile("a.csv", "InvoiceId\nINV-1\nINV-1\nINV-1\n");
        var fileB = WriteFile("b.csv", "InvoiceId\nINV-1\nINV-1\n");

        // ACT
        var result = Compare(fileA, fileB, Rule("InvoiceId"), new List<string> { "InvoiceId" });

        // ASSERT
        Assert.AreEqual(2, result.Matched);
        Assert.AreEqual(1, result.OnlyInA);
        Assert.AreEqual(0, result.OnlyInB);
    }

    [TestMethod]
    public void it_matches_files_with_different_headers_and_leaves_missing_columns_empty()
    {
        // ARRANGE
        var fileA = WriteFile("a.csv", "InvoiceId,Amount\nINV-1,10\n");
        var fileB = WriteFile("b.csv", "InvoiceId,Currency\nINV-1,EUR\n");

        // ACT
        var result = Compare(fileA, fileB, Rule("InvoiceId"), new List<string> { "InvoiceId", "Amount", "Currency" });

        // ASSERT
        Assert.AreEqual(1, result.Matched);
        Assert.AreEqual(
            "A.InvoiceId,A.Amount,A.Currency,B.InvoiceId,B.Amount,B.Currency\r\nINV-1,10,,INV-1,,EUR\r\n",
            ReadOutput("matched.csv"));
    }

    [TestMethod]
    public void it_leaves_malformed_rows_out_of_the_comparison()
    {
        // ARRANGE
        var fileA = WriteFile("a.csv", "InvoiceId,Amount\nINV-1,10\nINV-2,20,extra\n");
        var fileB = WriteFile("b.csv", "InvoiceId,Amount\nINV-1,10\n");

        // ACT
        var result = Compare(fileA, fileB, Rule("InvoiceId"), new List<string> { "InvoiceId", "Amount" });

        // ASSERT
        Assert.AreEqual(1, result.TotalA);
        Assert.AreEqual(1, result.Matched);
        Assert.AreEqual(0, result.OnlyInA);
    }

    /// <summary>
    /// Runs the comparison with the three output files in the test folder.
    /// matched.csv gets every column twice (A. and B.); the only-in files get the columns as they are.
    /// </summary>
    private ComparisonResult Compare(string fileA, string fileB, MatchingRule rule, List<string> columns)
    {
        var matchedColumns = new List<string>();
        foreach (var column in columns)
        {
            matchedColumns.Add(RowComparisonService.ColumnPrefixA + column);
        }
        foreach (var column in columns)
        {
            matchedColumns.Add(RowComparisonService.ColumnPrefixB + column);
        }

        using var matchedWriter = repository.CreateWriter(Path.Combine(folder, "matched.csv"), matchedColumns);
        using var onlyInAWriter = repository.CreateWriter(Path.Combine(folder, "only-in-folderA.csv"), columns);
        using var onlyInBWriter = repository.CreateWriter(Path.Combine(folder, "only-in-folderB.csv"), columns);

        return comparisonService.Compare(fileA, fileB, rule, matchedWriter, onlyInAWriter, onlyInBWriter);
    }

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, content);
        return path;
    }

    private string ReadOutput(string name)
    {
        return File.ReadAllText(Path.Combine(folder, name));
    }

    private static MatchingRule Rule(params string[] fields)
    {
        return new MatchingRule { MatchingFields = fields.ToList(), CaseSensitive = false, Trim = true };
    }
}
