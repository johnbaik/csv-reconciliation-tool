using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Services;

namespace CsvReconciliation.UnitTests.Services;

[TestClass]
public class RowKeyServiceTests
{
    private readonly RowKeyService keyService = new RowKeyService();

    [TestMethod]
    public void it_matches_values_with_different_case_when_case_insensitive()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        // ACT
        var keyA = keyService.BuildKey(Row("InvoiceId", "inv-001"), rule);
        var keyB = keyService.BuildKey(Row("InvoiceId", "INV-001"), rule);

        // ASSERT
        Assert.AreEqual(keyA, keyB);
    }

    [TestMethod]
    public void it_does_not_match_values_with_different_case_when_case_sensitive()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: true, trim: false, "InvoiceId");

        // ACT
        var keyA = keyService.BuildKey(Row("InvoiceId", "inv-001"), rule);
        var keyB = keyService.BuildKey(Row("InvoiceId", "INV-001"), rule);

        // ASSERT
        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void it_ignores_surrounding_spaces_when_trim_is_on()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: true, "InvoiceId");

        // ACT
        var keyA = keyService.BuildKey(Row("InvoiceId", "  INV-001 "), rule);
        var keyB = keyService.BuildKey(Row("InvoiceId", "INV-001"), rule);

        // ASSERT
        Assert.AreEqual(keyA, keyB);
    }

    [TestMethod]
    public void it_keeps_surrounding_spaces_when_trim_is_off()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        // ACT
        var keyA = keyService.BuildKey(Row("InvoiceId", "  INV-001 "), rule);
        var keyB = keyService.BuildKey(Row("InvoiceId", "INV-001"), rule);

        // ASSERT
        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void it_matches_a_composite_key_only_when_both_fields_match()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: true, "FirstName", "LastName");

        // ACT
        var john = keyService.BuildKey(Row("FirstName", "John", "LastName", "Smith"), rule);
        var sameJohn = keyService.BuildKey(Row("FirstName", " john ", "LastName", "SMITH"), rule);
        var otherJohn = keyService.BuildKey(Row("FirstName", "John", "LastName", "Brown"), rule);

        // ASSERT
        Assert.AreEqual(john, sameJohn);
        Assert.AreNotEqual(john, otherJohn);
    }

    [TestMethod]
    public void it_keeps_the_fields_of_a_composite_key_apart()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: false, "FirstName", "LastName");

        // ACT
        var keyA = keyService.BuildKey(Row("FirstName", "AB", "LastName", "C"), rule);
        var keyB = keyService.BuildKey(Row("FirstName", "A", "LastName", "BC"), rule);

        // ASSERT
        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void it_uses_an_empty_value_for_a_missing_column()
    {
        // ARRANGE
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        // ACT
        var key = keyService.BuildKey(Row("Amount", "10"), rule);

        // ASSERT
        Assert.AreEqual(string.Empty, key);
    }

    private static MatchingRule CreateRule(bool caseSensitive, bool trim, params string[] fields)
    {
        return new MatchingRule
        {
            MatchingFields = fields.ToList(),
            CaseSensitive = caseSensitive,
            Trim = trim,
        };
    }

    /// <summary>
    /// Builds a row from pairs of column name and value, e.g. Row("InvoiceId", "INV-001").
    /// </summary>
    private static Dictionary<string, string> Row(params string[] columnsAndValues)
    {
        var row = new Dictionary<string, string>();

        for (var i = 0; i < columnsAndValues.Length; i += 2)
        {
            row[columnsAndValues[i]] = columnsAndValues[i + 1];
        }

        return row;
    }
}
