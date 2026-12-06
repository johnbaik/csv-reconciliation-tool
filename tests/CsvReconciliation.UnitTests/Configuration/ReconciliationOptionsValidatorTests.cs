using CsvReconciliation.Core.Configuration;

namespace CsvReconciliation.UnitTests.Configuration;

[TestClass]
public class ReconciliationOptionsValidatorTests
{
    private readonly ReconciliationOptionsValidator validator = new ReconciliationOptionsValidator();

    [TestMethod]
    public void it_accepts_existing_folders_and_rules_file()
    {
        // ARRANGE
        var rulesPath = Path.GetTempFileName();
        var options = new ReconciliationOptions
        {
            FolderA = Path.GetTempPath(),
            FolderB = Path.GetTempPath(),
            RulesPath = rulesPath,
        };

        try
        {
            // ACT
            var result = validator.Validate(name: null, options);

            // ASSERT
            Assert.IsTrue(result.Succeeded);
        }
        finally
        {
            File.Delete(rulesPath);
        }
    }

    [TestMethod]
    public void it_reports_each_missing_folder_and_rules_file()
    {
        // ARRANGE
        var missing = Path.Combine(Path.GetTempPath(), "folder-that-does-not-exist");
        var options = new ReconciliationOptions
        {
            FolderA = missing,
            FolderB = missing,
            RulesPath = Path.Combine(missing, "rules.json"),
        };

        // ACT
        var result = validator.Validate(name: null, options);

        // ASSERT
        Assert.IsTrue(result.Failed);
        Assert.HasCount(3, result.Failures!);
    }

    [TestMethod]
    public void it_rejects_a_pairing_mode_that_is_not_one_of_the_two_modes()
    {
        // ARRANGE
        var options = new ReconciliationOptions
        {
            FolderA = Path.GetTempPath(),
            FolderB = Path.GetTempPath(),
            RulesPath = Path.GetTempPath(),
            PairingMode = (PairingMode)5
        };

        // ACT
        var result = validator.Validate(name: null, options);

        // ASSERT
        Assert.IsTrue(result.Failed);
        CollectionAssert.Contains(result.Failures!.ToList(), "PairingMode must be ByFileName or AllAgainstAll.");
    }
}
