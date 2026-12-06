using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.Tests.Repositories;

[TestClass]
public class CsvFileRepositoryTests
{
    private string csvPath = string.Empty;

    [TestInitialize]
    public void CreateCsvFilePath()
    {
        csvPath = Path.Combine(Path.GetTempPath(), $"data-{Guid.NewGuid():N}.csv");
    }

    [TestCleanup]
    public void DeleteCsvFile()
    {
        File.Delete(csvPath);
    }

    [TestMethod]
    public void ListCsvFiles_ReturnsOnlyCsvFilesSortedByName()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;

        try
        {
            File.WriteAllText(Path.Combine(folder, "Orders.csv"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "Customers.csv"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "notes.txt"), string.Empty);

            var files = CreateRepository().ListCsvFiles(folder);

            CollectionAssert.AreEqual(
                new[] { Path.Combine(folder, "Customers.csv"), Path.Combine(folder, "Orders.csv") },
                files);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void ReadColumns_WithHeader_ReturnsHeaderNames()
    {
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10\n");

        var columns = CreateRepository().ReadColumns(csvPath);

        CollectionAssert.AreEqual(new[] { "InvoiceId", "Amount" }, columns);
    }

    [TestMethod]
    public void ReadColumns_WithoutHeader_NamesColumnsByPosition()
    {
        File.WriteAllText(csvPath, "INV-1,10\n");

        var columns = CreateRepository(hasHeader: false).ReadColumns(csvPath);

        CollectionAssert.AreEqual(new[] { "Column1", "Column2" }, columns);
    }

    [TestMethod]
    public void ReadRows_WithHeader_ReturnsValuesByColumnName()
    {
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10\nINV-2,20\n");

        var rows = CreateRepository().ReadRows(csvPath).ToList();

        Assert.HasCount(2, rows);
        Assert.AreEqual("INV-1", rows[0].Values["InvoiceId"]);
        Assert.AreEqual("10", rows[0].Values["Amount"]);
        Assert.AreEqual(2, rows[0].RowNumber);
        Assert.AreEqual("INV-2", rows[1].Values["InvoiceId"]);
        Assert.IsNull(rows[1].Error);
    }

    [TestMethod]
    public void ReadRows_WithoutHeader_FirstRowIsARecord()
    {
        File.WriteAllText(csvPath, "INV-1,10\nINV-2,20\n");

        var rows = CreateRepository(hasHeader: false).ReadRows(csvPath).ToList();

        Assert.HasCount(2, rows);
        Assert.AreEqual("INV-1", rows[0].Values["Column1"]);
    }

    [TestMethod]
    public void ReadRows_OtherDelimiter_SplitsOnIt()
    {
        File.WriteAllText(csvPath, "InvoiceId;Amount\nINV-1;10,50\n");

        var rows = CreateRepository(delimiter: ";").ReadRows(csvPath).ToList();

        Assert.AreEqual("10,50", rows[0].Values["Amount"]);
    }

    [TestMethod]
    public void ReadRows_QuotedFieldWithDelimiter_IsOneValue()
    {
        File.WriteAllText(csvPath, "Name,City\n\"Smith, John\",Athens\n");

        var rows = CreateRepository().ReadRows(csvPath).ToList();

        Assert.AreEqual("Smith, John", rows[0].Values["Name"]);
    }

    [TestMethod]
    public void ReadRows_WrongNumberOfFields_ReturnsMalformedRowAndContinues()
    {
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10,extra\nINV-2,20\n");

        var rows = CreateRepository().ReadRows(csvPath).ToList();

        Assert.HasCount(2, rows);
        Assert.IsNotNull(rows[0].Error);
        Assert.AreEqual("INV-1,10,extra", rows[0].RawText);
        Assert.AreEqual(2, rows[0].RowNumber);
        Assert.IsNull(rows[1].Error);
    }

    [TestMethod]
    public void ReadRows_MisplacedQuote_ReturnsMalformedRowAndContinues()
    {
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV\"1,10\nINV-2,20\n");

        var rows = CreateRepository().ReadRows(csvPath).ToList();

        Assert.HasCount(2, rows);
        Assert.IsNotNull(rows[0].Error);
        Assert.IsNull(rows[1].Error);
        Assert.AreEqual("INV-2", rows[1].Values["InvoiceId"]);
    }

    [TestMethod]
    public void ReadRows_EmptyFile_ReturnsNoRows()
    {
        File.WriteAllText(csvPath, string.Empty);

        var rows = CreateRepository().ReadRows(csvPath).ToList();

        Assert.IsEmpty(rows);
    }

    [TestMethod]
    public void CreateWriter_WritesHeaderAndRowsInColumnOrder()
    {
        using (var writer = CreateRepository().CreateWriter(csvPath, new List<string> { "InvoiceId", "Amount" }))
        {
            writer.WriteRow(new Dictionary<string, string> { ["Amount"] = "10", ["InvoiceId"] = "INV-1" });
        }

        Assert.AreEqual("InvoiceId,Amount\r\nINV-1,10\r\n", File.ReadAllText(csvPath));
    }

    [TestMethod]
    public void CreateWriter_MissingColumn_IsWrittenEmpty()
    {
        using (var writer = CreateRepository().CreateWriter(csvPath, new List<string> { "InvoiceId", "Amount" }))
        {
            writer.WriteRow(new Dictionary<string, string> { ["InvoiceId"] = "INV-1" });
        }

        Assert.AreEqual("InvoiceId,Amount\r\nINV-1,\r\n", File.ReadAllText(csvPath));
    }

    [TestMethod]
    public void CreateWriter_ValueWithDelimiter_IsQuotedAndReadsBack()
    {
        var repository = CreateRepository();

        using (var writer = repository.CreateWriter(csvPath, new List<string> { "Name" }))
        {
            writer.WriteRow(new Dictionary<string, string> { ["Name"] = "Smith, John" });
        }

        var rows = repository.ReadRows(csvPath).ToList();
        Assert.AreEqual("Smith, John", rows[0].Values["Name"]);
    }

    [TestMethod]
    public void CreateWriter_MissingFolder_IsCreated()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(folder, "out.csv");

        try
        {
            using (var writer = CreateRepository().CreateWriter(path, new List<string> { "InvoiceId" }))
            {
                writer.WriteRow(new Dictionary<string, string> { ["InvoiceId"] = "INV-1" });
            }

            Assert.IsTrue(File.Exists(path));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static CsvFileRepository CreateRepository(bool hasHeader = true, string delimiter = ",")
    {
        var options = new ReconciliationOptions { HasHeader = hasHeader, Delimiter = delimiter };
        return new CsvFileRepository(Options.Create(options));
    }
}
