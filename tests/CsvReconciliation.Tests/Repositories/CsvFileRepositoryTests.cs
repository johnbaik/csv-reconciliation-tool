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

    private static CsvFileRepository CreateRepository(bool hasHeader = true, string delimiter = ",")
    {
        var options = new ReconciliationOptions { HasHeader = hasHeader, Delimiter = delimiter };
        return new CsvFileRepository(Options.Create(options));
    }
}
