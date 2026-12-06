using CsvReconciliation.Core.Repositories;

namespace CsvReconciliation.UnitTests.Repositories;

[TestClass]
public class JsonMatchingRuleRepositoryTests
{
    private readonly JsonMatchingRuleRepository repository = new JsonMatchingRuleRepository();
    private string rulesPath = string.Empty;

    [TestInitialize]
    public void CreateRulesFilePath()
    {
        rulesPath = Path.GetTempFileName();
    }

    [TestCleanup]
    public void DeleteRulesFile()
    {
        File.Delete(rulesPath);
    }

    [TestMethod]
    public async Task it_reads_a_single_field_rule_with_all_its_settings()
    {
        // ARRANGE
        File.WriteAllText(rulesPath, """{ "matchingFields": ["InvoiceId"], "caseSensitive": true, "trim": true }""");

        // ACT
        var rule = await repository.LoadAsync(rulesPath);

        // ASSERT
        CollectionAssert.AreEqual(new[] { "InvoiceId" }, rule.MatchingFields);
        Assert.IsTrue(rule.CaseSensitive);
        Assert.IsTrue(rule.Trim);
    }

    [TestMethod]
    public async Task it_reads_a_composite_rule_of_two_fields()
    {
        // ARRANGE
        File.WriteAllText(rulesPath, """{ "matchingFields": ["FirstName", "LastName"], "caseSensitive": false, "trim": true }""");

        // ACT
        var rule = await repository.LoadAsync(rulesPath);

        // ASSERT
        CollectionAssert.AreEqual(new[] { "FirstName", "LastName" }, rule.MatchingFields);
    }

    [TestMethod]
    public async Task it_is_case_insensitive_when_the_rule_does_not_say()
    {
        // ARRANGE
        File.WriteAllText(rulesPath, """{ "matchingFields": ["InvoiceId"] }""");

        // ACT
        var rule = await repository.LoadAsync(rulesPath);

        // ASSERT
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
    public async Task it_rejects_an_invalid_rule(string json)
    {
        // ARRANGE
        File.WriteAllText(rulesPath, json);

        // ACT & ASSERT
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => repository.LoadAsync(rulesPath));
    }
}
