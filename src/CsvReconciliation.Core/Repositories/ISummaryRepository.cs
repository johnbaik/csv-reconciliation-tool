namespace CsvReconciliation.Core.Repositories;

/// <summary>
/// Saves the summaries of a run.
/// </summary>
public interface ISummaryRepository
{
    /// <summary>
    /// Writes the summary to a file, creating the folder when it does not exist.
    /// </summary>
    void Save<T>(string path, T summary);
}
