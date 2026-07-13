using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Benchmarking;

public sealed record BenchmarkRunResult
{
    public required BenchmarkRunMetadata Metadata { get; init; }
    public required BenchmarkScenario Scenario { get; init; }
    public required LatencySummary Latency { get; init; }
    public int TotalRequestsAttempted { get; init; }
    public int SuccessfulRequests { get; init; }
    public int FailedRequests { get; init; }
    public int TimedOutRequests { get; init; }
    public TimeSpan ActualDuration { get; init; }
    public ServerProcessMetricSummary? ServerMetricSummary { get; init; }
    public IReadOnlyList<RequestTiming> RequestTimings { get; init; } = Array.Empty<RequestTiming>();
    public IReadOnlyList<ServerProcessMetricSample> ServerMetricSamples { get; init; } = Array.Empty<ServerProcessMetricSample>();
    public double RequestsPerSecond => ActualDuration.TotalSeconds <= 0 ? 0 : SuccessfulRequests / ActualDuration.TotalSeconds;
}