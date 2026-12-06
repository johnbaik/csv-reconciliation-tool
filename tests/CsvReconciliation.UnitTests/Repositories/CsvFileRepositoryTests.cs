using CsvReconciliation.Core.Configuration;
using CsvReconciliation.Core.Repositories;
using Microsoft.Extensions.Options;

namespace CsvReconciliation.UnitTests.Repositories;

[TestClass]
public class CsvFileRepositoryTests
{
    private string folder = string.Empty;
    private string csvPath = string.Empty;

    [TestInitialize]
    public void CreateFolder()
    {
        folder = Directory.CreateTempSubdirectory().FullName;
        csvPath = Path.Combine(folder, "data.csv");
    }

    [TestCleanup]
    public void DeleteFolder()
    {
        Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void it_lists_only_the_csv_files_sorted_by_name()
    {
        // ARRANGE
        File.WriteAllText(Path.Combine(folder, "Orders.csv"), string.Empty);
        File.WriteAllText(Path.Combine(folder, "Customers.csv"), string.Empty);
        File.WriteAllText(Path.Combine(folder, "notes.txt"), string.Empty);

        // ACT
        var files = CreateRepository().ListCsvFiles(folder);

        // ASSERT
        CollectionAssert.AreEqual(
            new[] { Path.Combine(folder, "Customers.csv"), Path.Combine(folder, "Orders.csv") },
            files);
    }

    [TestMethod]
    public void it_reads_the_column_names_from_the_header()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10\n");

        // ACT
        var columns = CreateRepository().ReadColumns(csvPath);

        // ASSERT
        CollectionAssert.AreEqual(new[] { "InvoiceId", "Amount" }, columns);
    }

    [TestMethod]
    public void it_names_the_columns_by_position_when_there_is_no_header()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "INV-1,10\n");

        // ACT
        var columns = CreateRepository(hasHeader: false).ReadColumns(csvPath);

        // ASSERT
        CollectionAssert.AreEqual(new[] { "Column1", "Column2" }, columns);
    }

    [TestMethod]
    public void it_reads_the_values_of_each_row_by_column_name()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10\nINV-2,20\n");

        // ACT
        var rows = CreateRepository().ReadRows(csvPath).ToList();

        // ASSERT
        Assert.HasCount(2, rows);
        Assert.AreEqual("INV-1", rows[0].Values["InvoiceId"]);
        Assert.AreEqual("10", rows[0].Values["Amount"]);
        Assert.AreEqual(2, rows[0].RowNumber);
        Assert.AreEqual("INV-2", rows[1].Values["InvoiceId"]);
        Assert.IsNull(rows[1].Error);
    }

    [TestMethod]
    public void it_reads_the_first_row_as_data_when_there_is_no_header()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "INV-1,10\nINV-2,20\n");

        // ACT
        var rows = CreateRepository(hasHeader: false).ReadRows(csvPath).ToList();

        // ASSERT
        Assert.HasCount(2, rows);
        Assert.AreEqual("INV-1", rows[0].Values["Column1"]);
    }

    [TestMethod]
    public void it_splits_the_fields_on_the_configured_delimiter()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "InvoiceId;Amount\nINV-1;10,50\n");

        // ACT
        var rows = CreateRepository(delimiter: ";").ReadRows(csvPath).ToList();

        // ASSERT
        Assert.AreEqual("10,50", rows[0].Values["Amount"]);
    }

    [TestMethod]
    public void it_reads_a_quoted_field_with_the_delimiter_inside_as_one_value()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "Name,City\n\"Smith, John\",Athens\n");

        // ACT
        var rows = CreateRepository().ReadRows(csvPath).ToList();

        // ASSERT
        Assert.AreEqual("Smith, John", rows[0].Values["Name"]);
    }

    [TestMethod]
    public void it_returns_a_row_with_the_wrong_number_of_fields_as_malformed_and_continues()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV-1,10,extra\nINV-2,20\n");

        // ACT
        var rows = CreateRepository().ReadRows(csvPath).ToList();

        // ASSERT
        Assert.HasCount(2, rows);
        Assert.IsNotNull(rows[0].Error);
        Assert.AreEqual("INV-1,10,extra", rows[0].RawText);
        Assert.AreEqual(2, rows[0].RowNumber);
        Assert.IsNull(rows[1].Error);
    }

    [TestMethod]
    public void it_returns_a_row_with_a_misplaced_quote_as_malformed_and_continues()
    {
        // ARRANGE
        File.WriteAllText(csvPath, "InvoiceId,Amount\nINV\"1,10\nINV-2,20\n");

        // ACT
        var rows = CreateRepository().ReadRows(csvPath).ToList();

        // ASSERT
        Assert.HasCount(2, rows);
        Assert.IsNotNull(rows[0].Error);
        Assert.IsNull(rows[1].Error);
        Assert.AreEqual("INV-2", rows[1].Values["InvoiceId"]);
    }

    [TestMethod]
    public void it_returns_no_rows_for_an_empty_file()
    {
        // ARRANGE
        File.WriteAllText(csvPath, string.Empty);

        // ACT
        var rows = CreateRepository().ReadRows(csvPath).ToList();

        // ASSERT
        Assert.IsEmpty(rows);
    }

    [TestMethod]
    public void it_writes_the_header_and_the_rows_in_column_order()
    {
        // ARRANGE
        var columns = new List<string> { "InvoiceId", "Amount" };
        var row = new Dictionary<string, string> { ["Amount"] = "10", ["InvoiceId"] = "INV-1" };

        // ACT
        using (var writer = CreateRepository().CreateOutputWriter(csvPath, columns))
        {
            writer.WriteRow(row);
        }

        // ASSERT
        Assert.AreEqual("InvoiceId,Amount\r\nINV-1,10\r\n", File.ReadAllText(csvPath));
    }

    [TestMethod]
    public void it_writes_a_missing_column_as_an_empty_value()
    {
        // ARRANGE
        var columns = new List<string> { "InvoiceId", "Amount" };
        var row = new Dictionary<string, string> { ["InvoiceId"] = "INV-1" };

        // ACT
        using (var writer = CreateRepository().CreateOutputWriter(csvPath, columns))
        {
            writer.WriteRow(row);
        }

        // ASSERT
        Assert.AreEqual("InvoiceId,Amount\r\nINV-1,\r\n", File.ReadAllText(csvPath));
    }

    [TestMethod]
    public void it_quotes_a_value_with_the_delimiter_so_it_reads_back_the_same()
    {
        // ARRANGE
        var repository = CreateRepository();
        var row = new Dictionary<string, string> { ["Name"] = "Smith, John" };

        // ACT
        using (var writer = repository.CreateOutputWriter(csvPath, new List<string> { "Name" }))
        {
            writer.WriteRow(row);
        }

        // ASSERT
        var rows = repository.ReadRows(csvPath).ToList();
        Assert.AreEqual("Smith, John", rows[0].Values["Name"]);
    }

    [TestMethod]
    public void it_creates_the_output_folder_when_it_does_not_exist()
    {
        // ARRANGE
        var path = Path.Combine(folder, "missing-folder", "out.csv");

        // ACT
        using (var writer = CreateRepository().CreateOutputWriter(path, new List<string> { "InvoiceId" }))
        {
            writer.WriteRow(new Dictionary<string, string> { ["InvoiceId"] = "INV-1" });
        }

        // ASSERT
        Assert.IsTrue(File.Exists(path));
    }

    [TestMethod]
    public void it_writes_every_row_whole_when_many_threads_write_at_the_same_time()
    {
        // ARRANGE
        var repository = CreateRepository();
        var columns = new List<string> { "Thread", "Row", "Text" };

        // ACT
        using (var writer = repository.CreateOutputWriter(csvPath, columns))
        {
            Parallel.For(0, 8, thread =>
            {
                for (var row = 0; row < 1000; row++)
                {
                    writer.WriteRow(new Dictionary<string, string>
                    {
                        ["Thread"] = thread.ToString(),
                        ["Row"] = row.ToString(),
                        ["Text"] = "some, text"
                    });
                }
            });
        }

        // ASSERT
        var rows = repository.ReadRows(csvPath).ToList();
        Assert.HasCount(8000, rows);
        foreach (var row in rows)
        {
            Assert.IsNull(row.Error);
            Assert.AreEqual("some, text", row.Values["Text"]);
        }
    }

    [TestMethod]
    public void it_writes_a_bucket_without_a_header_when_the_files_have_none()
    {
        // ARRANGE
        var repository = CreateRepository(hasHeader: false);
        var row = new Dictionary<string, string> { ["Column1"] = "INV-1", ["Column2"] = "10" };

        // ACT
        using (var writer = repository.CreateBucketWriter(csvPath, new List<string> { "Column1", "Column2" }))
        {
            writer.WriteRow(row);
        }

        // ASSERT
        Assert.AreEqual("INV-1,10\r\n", File.ReadAllText(csvPath));
    }

    private static CsvFileRepository CreateRepository(bool hasHeader = true, string delimiter = ",")
    {
        var options = new ReconciliationOptions { HasHeader = hasHeader, Delimiter = delimiter };
        return new CsvFileRepository(Options.Create(options));
    }
}
