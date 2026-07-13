namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Represents the latency distribution for successful requests in a benchmark run.
/// </summary>
/// <param name="Minimum">The shortest observed request duration.</param>
/// <param name="Average">The arithmetic mean request duration.</param>
/// <param name="P50">The 50th percentile request duration.</param>
/// <param name="P95">The 95th percentile request duration.</param>
/// <param name="P99">The 99th percentile request duration.</param>
/// <param name="Maximum">The longest observed request duration.</param>
public sealed record LatencySummary(
    TimeSpan Minimum,
    TimeSpan Average,
    TimeSpan P50,
    TimeSpan P95,
    TimeSpan P99,
    TimeSpan Maximum)
{
    public static LatencySummary Empty { get; } = new(
        Minimum: TimeSpan.Zero,
        Average: TimeSpan.Zero,
        P50: TimeSpan.Zero,
        P95: TimeSpan.Zero,
        P99: TimeSpan.Zero,
        Maximum: TimeSpan.Zero);
}