namespace WcfPerformanceLab.Metrics;

public static class MetricsAggregator
{
    public static LatencySummary Summarize(IEnumerable<TimeSpan> latencies)
    {
        ArgumentNullException.ThrowIfNull(latencies);

        var ordered = latencies
            .OrderBy(static value => value)
            .ToArray();

        if (ordered.Length == 0)
        {
            return LatencySummary.Empty;
        }

        var averageTicks = Convert.ToInt64(ordered.Average(static value => value.Ticks));

        return new LatencySummary(
            Minimum: ordered[0],
            Average: TimeSpan.FromTicks(averageTicks),
            P50: Percentile(ordered, 0.50),
            P95: Percentile(ordered, 0.95),
            P99: Percentile(ordered, 0.99),
            Maximum: ordered[^1]);
    }

    public static ServerProcessMetricSummary? Summarize(
        IReadOnlyList<ServerProcessMetricSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        if (samples.Count == 0)
        {
            return null;
        }

        var ordered = samples
            .OrderBy(static sample => sample.Timestamp)
            .ToArray();

        var averageCpuPercent = ordered.Average(static sample => sample.ProcessCpuPercent);
        var peakCpuPercent = ordered.Max(static sample => sample.ProcessCpuPercent);
        var averagePrivateMemoryMb = ordered.Average(static sample => sample.PrivateMemoryMb);
        var peakPrivateMemoryMb = ordered.Max(static sample => sample.PrivateMemoryMb);
        var averageWorkingSetMemoryMb = ordered.Average(static sample => sample.WorkingSetMemoryMb);
        var peakWorkingSetMemoryMb = ordered.Max(static sample => sample.WorkingSetMemoryMb);
        var averageThreadCount = ordered.Average(static sample => sample.ThreadCount); 
        var peakThreadCount = ordered.Max(static sample => sample.ThreadCount);
        var firstSampleProcessUptime = ordered[0].ProcessUptime;
        var lastSampleProcessUptime = ordered[^1].ProcessUptime;
        
        return new ServerProcessMetricSummary(
            SampleCount: ordered.Length,
            AverageCpuPercent: averageCpuPercent,
            PeakCpuPercent: peakCpuPercent,
            AveragePrivateMemoryMb: averagePrivateMemoryMb,
            PeakPrivateMemoryMb: peakPrivateMemoryMb,
            AverageWorkingSetMemoryMb: averageWorkingSetMemoryMb,
            PeakWorkingSetMemoryMb: peakWorkingSetMemoryMb,
            AverageThreadCount: averageThreadCount,
            PeakThreadCount: peakThreadCount,
            FirstSampleProcessUptime: firstSampleProcessUptime,
            LastSampleProcessUptime: lastSampleProcessUptime);
    }

    private static TimeSpan Percentile(IReadOnlyList<TimeSpan> ordered, double percentile)
    {
        if (ordered.Count == 0)
        {
            return TimeSpan.Zero;
        }

        var index = (int)Math.Ceiling(percentile * ordered.Count) - 1;

        return ordered[Math.Clamp(index, 0, ordered.Count - 1)];
    }
}