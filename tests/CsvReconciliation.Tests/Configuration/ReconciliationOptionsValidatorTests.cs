using CsvReconciliation.Core.Configuration;

namespace CsvReconciliation.Tests.Configuration;

[TestClass]
public class ReconciliationOptionsValidatorTests
{
    private readonly ReconciliationOptionsValidator validator = new ReconciliationOptionsValidator();

    [TestMethod]
    public void Validate_ExistingFoldersAndRulesFile_Succeeds()
    {
        var rulesPath = Path.GetTempFileName();
        try
        {
            var options = new ReconciliationOptions
            {
                FolderA = Path.GetTempPath(),
                FolderB = Path.GetTempPath(),
                RulesPath = rulesPath,
            };

            var result = validator.Validate(name: null, options);

            Assert.IsTrue(result.Succeeded);
        }
        finally
        {
            File.Delete(rulesPath);
        }
    }

    [TestMethod]
    public void Validate_MissingFoldersAndRulesFile_ReportsEachOne()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var options = new ReconciliationOptions
        {
            FolderA = missing,
            FolderB = missing,
            RulesPath = Path.Combine(missing, "rules.json"),
        };

        var result = validator.Validate(name: null, options);

        Assert.IsTrue(result.Failed);
        Assert.HasCount(3, result.Failures!);
    }
}
