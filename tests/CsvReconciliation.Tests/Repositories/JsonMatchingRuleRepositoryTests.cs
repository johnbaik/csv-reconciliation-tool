using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.Tests.Repositories;

[TestClass]
public class JsonMatchingRuleRepositoryTests
{
    private readonly JsonMatchingRuleRepository repository = new JsonMatchingRuleRepository();
    private string rulesPath = string.Empty;

    [TestInitialize]
    public void CreateRulesFilePath()
    {
        rulesPath = Path.Combine(Path.GetTempPath(), $"rules-{Guid.NewGuid():N}.json");
    }

    [TestCleanup]
    public void DeleteRulesFile()
    {
        File.Delete(rulesPath);
    }

    [TestMethod]
    public async Task LoadAsync_SingleField_ReadsAllSettings()
    {
        File.WriteAllText(rulesPath, """{ "matchingFields": ["InvoiceId"], "caseSensitive": true, "trim": true }""");

        var rule = await repository.LoadAsync(rulesPath);

        CollectionAssert.AreEqual(new[] { "InvoiceId" }, rule.MatchingFields);
        Assert.IsTrue(rule.CaseSensitive);
        Assert.IsTrue(rule.Trim);
    }

    [TestMethod]
    public async Task LoadAsync_CompositeOfTwoFields_ReadsBothFields()
    {
        File.WriteAllText(rulesPath, """{ "matchingFields": ["FirstName", "LastName"], "caseSensitive": false, "trim": true }""");

        var rule = await repository.LoadAsync(rulesPath);

        CollectionAssert.AreEqual(new[] { "FirstName", "LastName" }, rule.MatchingFields);
    }

    [TestMethod]
    public async Task LoadAsync_OnlyMatchingFields_IsCaseInsensitiveByDefault()
    {
        File.WriteAllText(rulesPath, """{ "matchingFields": ["InvoiceId"] }""");

        var rule = await repository.LoadAsync(rulesPath);

        Assert.IsFalse(rule.CaseSensitive);
    }

    [TestMethod]
    [DataRow("""{ "matchingFields": [] }""")]
    [DataRow("""{ "matchingFields": ["A", "B", "C"] }""")]
    [DataRow("""{ "matchingFields": [" "] }""")]
    [DataRow("""{ "caseSensitive": true }""")]
    [DataRow("""{ "matchingFields": null }""")]
    [DataRow("""null""")]
    [DataRow("""{ "matchingFields": ["InvoiceId"] """)]
    public async Task LoadAsync_InvalidRule_ThrowsInvalidDataException(string json)
    {
        File.WriteAllText(rulesPath, json);

        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => repository.LoadAsync(rulesPath));
    }
}
