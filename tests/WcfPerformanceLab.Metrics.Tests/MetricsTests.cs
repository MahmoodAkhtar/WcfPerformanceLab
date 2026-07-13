using System.Globalization;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Metrics.Tests;

public sealed class MetricsTests
{
    [Fact]
    public void Latency_summary_is_empty_when_no_successful_latencies_are_available()
    {
        var summary = MetricsAggregator.Summarize(Array.Empty<TimeSpan>());

        Assert.Same(LatencySummary.Empty, summary);
        Assert.Equal(TimeSpan.Zero, summary.Minimum);
        Assert.Equal(TimeSpan.Zero, summary.Average);
        Assert.Equal(TimeSpan.Zero, summary.P50);
        Assert.Equal(TimeSpan.Zero, summary.P95);
        Assert.Equal(TimeSpan.Zero, summary.P99);
        Assert.Equal(TimeSpan.Zero, summary.Maximum);
    }

    [Fact]
    public void Latency_summary_sorts_values_and_uses_nearest_rank_percentiles()
    {
        var summary = MetricsAggregator.Summarize(
        [
            TimeSpan.FromMilliseconds(400),
            TimeSpan.FromMilliseconds(10),
            TimeSpan.FromMilliseconds(25),
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(200)
        ]);

        Assert.Equal(TimeSpan.FromMilliseconds(10), summary.Minimum);
        Assert.Equal(TimeSpan.FromMilliseconds(147), summary.Average);
        Assert.Equal(TimeSpan.FromMilliseconds(100), summary.P50);
        Assert.Equal(TimeSpan.FromMilliseconds(400), summary.P95);
        Assert.Equal(TimeSpan.FromMilliseconds(400), summary.P99);
        Assert.Equal(TimeSpan.FromMilliseconds(400), summary.Maximum);
    }

    [Fact]
    public void Server_metric_summary_is_null_when_no_samples_are_available()
    {
        var summary = MetricsAggregator.Summarize(Array.Empty<ServerProcessMetricSample>());

        Assert.Null(summary);
    }

    [Fact]
    public void Server_metric_summary_aggregates_samples_in_timestamp_order()
    {
        var summary = MetricsAggregator.Summarize(
        [
            Sample("2026-07-12T10:00:30Z", cpu: 45, privateMemory: 90, workingSet: 120, threads: 15, uptime: TimeSpan.FromSeconds(30)),
            Sample("2026-07-12T10:00:10Z", cpu: 15, privateMemory: 60, workingSet: 80, threads: 9, uptime: TimeSpan.FromSeconds(10)),
            Sample("2026-07-12T10:00:20Z", cpu: 30, privateMemory: 75, workingSet: 100, threads: 12, uptime: TimeSpan.FromSeconds(20))
        ]);

        Assert.NotNull(summary);
        Assert.Equal(3, summary.SampleCount);
        Assert.Equal(30, summary.AverageCpuPercent);
        Assert.Equal(45, summary.PeakCpuPercent);
        Assert.Equal(75, summary.AveragePrivateMemoryMb);
        Assert.Equal(90, summary.PeakPrivateMemoryMb);
        Assert.Equal(100, summary.AverageWorkingSetMemoryMb);
        Assert.Equal(120, summary.PeakWorkingSetMemoryMb);
        Assert.Equal(12, summary.AverageThreadCount);
        Assert.Equal(15, summary.PeakThreadCount);
        Assert.Equal(TimeSpan.FromSeconds(10), summary.FirstSampleProcessUptime);
        Assert.Equal(TimeSpan.FromSeconds(30), summary.LastSampleProcessUptime);
    }

    [Fact]
    public void Request_timing_factories_create_mutually_exclusive_outcomes()
    {
        var startedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero);
        var failureException = new InvalidOperationException("service fault");
        var timeoutException = new OperationCanceledException("request timeout");

        var success = RequestTiming.Success(startedAt, TimeSpan.FromMilliseconds(10));
        var failure = RequestTiming.Failure(startedAt, TimeSpan.FromMilliseconds(20), failureException);
        var timeout = RequestTiming.Timeout(startedAt, TimeSpan.FromMilliseconds(30), timeoutException);

        Assert.True(success.IsSuccessful);
        Assert.False(success.IsFailed);
        Assert.False(success.IsTimedOut);
        Assert.Null(success.ErrorType);
        Assert.Null(success.ErrorMessage);

        Assert.False(failure.IsSuccessful);
        Assert.True(failure.IsFailed);
        Assert.False(failure.IsTimedOut);
        Assert.Equal(nameof(InvalidOperationException), failure.ErrorType);
        Assert.Equal("service fault", failure.ErrorMessage);

        Assert.False(timeout.IsSuccessful);
        Assert.False(timeout.IsFailed);
        Assert.True(timeout.IsTimedOut);
        Assert.Equal(nameof(OperationCanceledException), timeout.ErrorType);
        Assert.Equal("request timeout", timeout.ErrorMessage);
    }

    [Fact]
    public void Metrics_reject_null_inputs()
    {
        Assert.Throws<ArgumentNullException>(() => MetricsAggregator.Summarize((IEnumerable<TimeSpan>)null!));
        Assert.Throws<ArgumentNullException>(() => MetricsAggregator.Summarize((IReadOnlyList<ServerProcessMetricSample>)null!));
        Assert.Throws<ArgumentNullException>(() =>
            RequestTiming.Failure(DateTimeOffset.UtcNow, TimeSpan.Zero, null!));
        Assert.Throws<ArgumentNullException>(() =>
            RequestTiming.Timeout(DateTimeOffset.UtcNow, TimeSpan.Zero, null!));
    }

    private static ServerProcessMetricSample Sample(
        string timestamp,
        double cpu,
        double privateMemory,
        double workingSet,
        int threads,
        TimeSpan uptime)
    {
        return new ServerProcessMetricSample(
            DateTimeOffset.Parse(timestamp, CultureInfo.InvariantCulture),
            cpu,
            privateMemory,
            workingSet,
            threads,
            uptime);
    }
}
