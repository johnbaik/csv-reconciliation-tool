using CsvReconciliation.Core.Models;
using CsvReconciliation.Core.Services;

namespace CsvReconciliation.Tests.Services;

[TestClass]
public class RecordKeyBuilderTests
{
    private readonly RecordKeyBuilder keyBuilder = new RecordKeyBuilder();

    [TestMethod]
    public void BuildKey_CaseInsensitive_DifferentCaseMatches()
    {
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        var keyA = keyBuilder.BuildKey(Record("InvoiceId", "inv-001"), rule);
        var keyB = keyBuilder.BuildKey(Record("InvoiceId", "INV-001"), rule);

        Assert.AreEqual(keyA, keyB);
    }

    [TestMethod]
    public void BuildKey_CaseSensitive_DifferentCaseDoesNotMatch()
    {
        var rule = CreateRule(caseSensitive: true, trim: false, "InvoiceId");

        var keyA = keyBuilder.BuildKey(Record("InvoiceId", "inv-001"), rule);
        var keyB = keyBuilder.BuildKey(Record("InvoiceId", "INV-001"), rule);

        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void BuildKey_Trim_SurroundingSpacesMatch()
    {
        var rule = CreateRule(caseSensitive: false, trim: true, "InvoiceId");

        var keyA = keyBuilder.BuildKey(Record("InvoiceId", "  INV-001 "), rule);
        var keyB = keyBuilder.BuildKey(Record("InvoiceId", "INV-001"), rule);

        Assert.AreEqual(keyA, keyB);
    }

    [TestMethod]
    public void BuildKey_NoTrim_SurroundingSpacesDoNotMatch()
    {
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        var keyA = keyBuilder.BuildKey(Record("InvoiceId", "  INV-001 "), rule);
        var keyB = keyBuilder.BuildKey(Record("InvoiceId", "INV-001"), rule);

        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void BuildKey_CompositeKey_MatchesOnlyWhenBothFieldsMatch()
    {
        var rule = CreateRule(caseSensitive: false, trim: true, "FirstName", "LastName");

        var john = keyBuilder.BuildKey(Record("FirstName", "John", "LastName", "Smith"), rule);
        var sameJohn = keyBuilder.BuildKey(Record("FirstName", " john ", "LastName", "SMITH"), rule);
        var otherJohn = keyBuilder.BuildKey(Record("FirstName", "John", "LastName", "Brown"), rule);

        Assert.AreEqual(john, sameJohn);
        Assert.AreNotEqual(john, otherJohn);
    }

    [TestMethod]
    public void BuildKey_CompositeKey_ValuesDoNotRunTogether()
    {
        var rule = CreateRule(caseSensitive: false, trim: false, "FirstName", "LastName");

        var keyA = keyBuilder.BuildKey(Record("FirstName", "AB", "LastName", "C"), rule);
        var keyB = keyBuilder.BuildKey(Record("FirstName", "A", "LastName", "BC"), rule);

        Assert.AreNotEqual(keyA, keyB);
    }

    [TestMethod]
    public void BuildKey_MissingColumn_CountsAsEmptyValue()
    {
        var rule = CreateRule(caseSensitive: false, trim: false, "InvoiceId");

        var key = keyBuilder.BuildKey(Record("Amount", "10"), rule);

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
    /// Builds a record from pairs of column name and value, e.g. Record("InvoiceId", "INV-001").
    /// </summary>
    private static Dictionary<string, string> Record(params string[] columnsAndValues)
    {
        var record = new Dictionary<string, string>();

        for (var i = 0; i < columnsAndValues.Length; i += 2)
        {
            record[columnsAndValues[i]] = columnsAndValues[i + 1];
        }

        return record;
    }
}
