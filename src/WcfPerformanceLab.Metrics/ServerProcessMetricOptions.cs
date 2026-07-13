namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Configures how operating-system metrics are sampled from an external
/// server process during a benchmark run.
/// </summary>
public sealed record ServerProcessMetricOptions
{
    /// <summary>
    /// Gets the interval between process metric samples.
    /// </summary>
    /// <remarks>
    /// CPU usage is calculated over the elapsed interval between consecutive
    /// process observations. Memory usage, thread count, and process uptime are
    /// point-in-time values captured at the end of each interval.
    /// </remarks>
    public TimeSpan SamplingInterval { get; init; } = TimeSpan.FromSeconds(1);
}