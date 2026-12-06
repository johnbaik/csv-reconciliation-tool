using CsvReconciliation.Core.Services;

namespace CsvReconciliation.UnitTests.Services;

[TestClass]
public class FilePairingServiceTests
{
    private readonly FilePairingService pairingService = new FilePairingService();

    [TestMethod]
    public void it_pairs_files_with_the_same_name()
    {
        // ARRANGE
        var filesA = new List<string> { "/a/Customers.csv", "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Customers.csv", "/b/Orders.csv" };

        // ACT
        var pairs = pairingService.PairByFileName(filesA, filesB);

        // ASSERT
        Assert.HasCount(2, pairs);
        Assert.AreEqual("Customers.csv", pairs[0].Name);
        Assert.AreEqual("/a/Customers.csv", pairs[0].PathA);
        Assert.AreEqual("/b/Customers.csv", pairs[0].PathB);
        Assert.AreEqual("Orders.csv", pairs[1].Name);
        Assert.AreEqual("/a/Orders.csv", pairs[1].PathA);
        Assert.AreEqual("/b/Orders.csv", pairs[1].PathB);
    }

    [TestMethod]
    public void it_reports_a_file_only_in_folder_a_as_missing_in_folder_b()
    {
        // ARRANGE
        var filesA = new List<string> { "/a/Orders.csv", "/a/Refunds.csv" };
        var filesB = new List<string> { "/b/Orders.csv" };

        // ACT
        var pairs = pairingService.PairByFileName(filesA, filesB);

        // ASSERT
        Assert.HasCount(2, pairs);
        Assert.AreEqual("Refunds.csv", pairs[1].Name);
        Assert.AreEqual("/a/Refunds.csv", pairs[1].PathA);
        Assert.IsNull(pairs[1].PathB);
    }

    [TestMethod]
    public void it_reports_a_file_only_in_folder_b_as_missing_in_folder_a()
    {
        // ARRANGE
        var filesA = new List<string> { "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Orders.csv", "/b/Refunds.csv" };

        // ACT
        var pairs = pairingService.PairByFileName(filesA, filesB);

        // ASSERT
        Assert.HasCount(2, pairs);
        Assert.AreEqual("Refunds.csv", pairs[1].Name);
        Assert.IsNull(pairs[1].PathA);
        Assert.AreEqual("/b/Refunds.csv", pairs[1].PathB);
    }

    [TestMethod]
    public void it_returns_no_pairs_when_there_are_no_files()
    {
        // ARRANGE
        var filesA = new List<string>();
        var filesB = new List<string>();

        // ACT
        var pairs = pairingService.PairByFileName(filesA, filesB);

        // ASSERT
        Assert.IsEmpty(pairs);
    }

    [TestMethod]
    public void it_pairs_every_file_of_folder_a_with_every_file_of_folder_b()
    {
        // ARRANGE
        var filesA = new List<string> { "/a/Customers.csv", "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Invoices.csv", "/b/Orders.csv", "/b/Refunds.csv" };

        // ACT
        var pairs = pairingService.PairAllAgainstAll(filesA, filesB);

        // ASSERT
        Assert.HasCount(6, pairs);
        CollectionAssert.AreEqual(
            new[] { "Customers-Invoices.csv", "Customers-Orders.csv", "Customers-Refunds.csv", "Orders-Invoices.csv", "Orders-Orders.csv", "Orders-Refunds.csv" },
            pairs.Select(pair => pair.Name).ToList());
        Assert.AreEqual("/a/Customers.csv", pairs[0].PathA);
        Assert.AreEqual("/b/Invoices.csv", pairs[0].PathB);
    }

    [TestMethod]
    public void it_has_no_missing_files_when_pairing_all_against_all()
    {
        // ARRANGE
        var filesA = new List<string> { "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Customers.csv" };

        // ACT
        var pairs = pairingService.PairAllAgainstAll(filesA, filesB);

        // ASSERT
        Assert.HasCount(1, pairs);
        Assert.IsNotNull(pairs[0].PathA);
        Assert.IsNotNull(pairs[0].PathB);
    }
}
