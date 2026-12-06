using CsvReconciliation.Core.Models;

namespace CsvReconciliation.Core.Services;

/// <summary>
/// Reconciles one file pair from start to end: output files, comparison and reconcile-summary.json.
/// </summary>
public interface IPairReconciliationService
{
    /// <summary>
    /// The pair must have both files. A large pair is split into WorkerCount parts that are compared in parallel.
    /// When a file cannot be read, the error is logged and returned in the summary, so the other pairs can continue.
    /// </summary>
    PairSummary Reconcile(FilePair pair, MatchingRule rule);
}
