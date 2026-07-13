namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Collects operating-system metrics from an external server process.
/// </summary>
public interface IServerProcessMetricCollector
{
    /// <summary>
    /// Collects process metric samples until collection is cancelled or the
    /// monitored process exits.
    /// </summary>
    /// <param name="processName">
    /// The operating-system process name without the executable extension.
    /// For example, use <c>LegacyWcfHost</c> rather than
    /// <c>LegacyWcfHost.exe</c>.
    /// </param>
    /// <param name="options">
    /// The options controlling how frequently process metrics are sampled.
    /// </param>
    /// <param name="cancellationToken">
    /// A token used to stop metric collection.
    /// </param>
    /// <returns>
    /// The process metric samples collected before cancellation or process exit.
    /// </returns>
    Task<IReadOnlyList<ServerProcessMetricSample>> CollectAsync(
        string processName,
        ServerProcessMetricOptions options,
        CancellationToken cancellationToken = default);
}