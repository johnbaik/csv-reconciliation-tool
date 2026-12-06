using CsvReconciliation.Core.Services;

namespace CsvReconciliation.Tests.Services;

[TestClass]
public class FilePairingServiceTests
{
    private readonly FilePairingService pairingService = new FilePairingService();

    [TestMethod]
    public void PairByFileName_SameNames_PairsThem()
    {
        var filesA = new List<string> { "/a/Customers.csv", "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Customers.csv", "/b/Orders.csv" };

        var pairs = pairingService.PairByFileName(filesA, filesB);

        Assert.HasCount(2, pairs);
        Assert.AreEqual("Customers.csv", pairs[0].Name);
        Assert.AreEqual("/a/Customers.csv", pairs[0].PathA);
        Assert.AreEqual("/b/Customers.csv", pairs[0].PathB);
        Assert.AreEqual("Orders.csv", pairs[1].Name);
        Assert.AreEqual("/a/Orders.csv", pairs[1].PathA);
        Assert.AreEqual("/b/Orders.csv", pairs[1].PathB);
    }

    [TestMethod]
    public void PairByFileName_FileOnlyInFolderA_IsMissingInB()
    {
        var filesA = new List<string> { "/a/Orders.csv", "/a/Refunds.csv" };
        var filesB = new List<string> { "/b/Orders.csv" };

        var pairs = pairingService.PairByFileName(filesA, filesB);

        Assert.HasCount(2, pairs);
        Assert.AreEqual("Refunds.csv", pairs[1].Name);
        Assert.AreEqual("/a/Refunds.csv", pairs[1].PathA);
        Assert.IsNull(pairs[1].PathB);
    }

    [TestMethod]
    public void PairByFileName_FileOnlyInFolderB_IsMissingInA()
    {
        var filesA = new List<string> { "/a/Orders.csv" };
        var filesB = new List<string> { "/b/Orders.csv", "/b/Refunds.csv" };

        var pairs = pairingService.PairByFileName(filesA, filesB);

        Assert.HasCount(2, pairs);
        Assert.AreEqual("Refunds.csv", pairs[1].Name);
        Assert.IsNull(pairs[1].PathA);
        Assert.AreEqual("/b/Refunds.csv", pairs[1].PathB);
    }

    [TestMethod]
    public void PairByFileName_NoFiles_ReturnsNoPairs()
    {
        var pairs = pairingService.PairByFileName(new List<string>(), new List<string>());

        Assert.IsEmpty(pairs);
    }
}
