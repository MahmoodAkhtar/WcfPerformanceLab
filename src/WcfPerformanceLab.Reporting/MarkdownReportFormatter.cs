using System.Globalization;
using System.Text;
using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Reporting;

public static class MarkdownReportFormatter
{
    public static string Format(BenchmarkRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var builder = new StringBuilder();

        AppendTitle(builder, result.Metadata);
        AppendRunOverview(builder, result.Metadata);
        AppendWorkload(builder, result.Scenario, result.ActualDuration);
        AppendRequestOutcomes(builder, result);
        AppendLatency(builder, result.Latency);
        AppendServerProcessMetrics(builder, result.ServerMetricSummary);

        return builder.ToString();
    }

    private static void AppendTitle(StringBuilder builder, BenchmarkRunMetadata metadata)
    {
        builder.AppendLine($"# {metadata.TargetName} benchmark report");
        builder.AppendLine();
    }

    private static void AppendRunOverview(StringBuilder builder, BenchmarkRunMetadata metadata)
    {
        builder.AppendLine("## Run overview");
        builder.AppendLine();
        AppendMetricTableHeader(builder, "Field");

        AppendMetric(builder, "Target", metadata.TargetName);
        AppendMetric(builder, "Hosting stack", metadata.HostingStack);
        AppendMetric(builder, "Target framework", metadata.TargetFramework);
        AppendMetric(builder, "Binding", metadata.Binding);
        AppendMetric(builder, "Contract strategy", metadata.ContractStrategy);
        AppendMetric(builder, "Started at", $"{metadata.StartedAt:O}");
        AppendMetric(builder, "Machine", metadata.MachineName);

        if (!string.IsNullOrWhiteSpace(metadata.Notes))
        {
            AppendMetric(builder, "Notes", metadata.Notes);
        }
    }

    private static void AppendWorkload(StringBuilder builder, BenchmarkScenario scenario, TimeSpan actualDuration)
    {
        builder.AppendLine();
        builder.AppendLine("## Workload");
        builder.AppendLine();
        AppendMetricTableHeader(builder);

        AppendMetric(builder, "Scenario", scenario.Name);
        AppendMetric(builder, "Concurrency", $"{FormatInteger(scenario.Concurrency)} workers");
        AppendMetric(builder, "Warm-up duration", FormatDuration(scenario.WarmupDuration));
        AppendMetric(builder, "Configured measured duration", FormatDuration(scenario.Duration));
        AppendMetric(builder, "Actual measured duration", FormatDuration(actualDuration));
        AppendMetric(builder, "Request timeout", FormatDuration(scenario.Timeout));
    }

    private static void AppendRequestOutcomes(StringBuilder builder, BenchmarkRunResult result)
    {
        builder.AppendLine();
        builder.AppendLine("## Request outcomes");
        builder.AppendLine();
        AppendMetricTableHeader(builder);

        AppendMetric(builder, "Requests attempted", FormatInteger(result.TotalRequestsAttempted));
        AppendMetric(builder, "Successful requests", FormatInteger(result.SuccessfulRequests));
        AppendMetric(builder, "Failed requests", FormatInteger(result.FailedRequests));
        AppendMetric(builder, "Timed-out requests", FormatInteger(result.TimedOutRequests));
        AppendMetric(builder, "Successful requests/sec", FormatNumber(result.RequestsPerSecond));
    }

    private static void AppendLatency(StringBuilder builder, LatencySummary latency)
    {
        builder.AppendLine();
        builder.AppendLine("## Successful-request latency");
        builder.AppendLine();
        builder.AppendLine("Latency values include successful requests only.");
        builder.AppendLine();
        AppendMetricTableHeader(builder);

        AppendMetric(builder, "Minimum", FormatMilliseconds(latency.Minimum));
        AppendMetric(builder, "Average", FormatMilliseconds(latency.Average));
        AppendMetric(builder, "p50", FormatMilliseconds(latency.P50));
        AppendMetric(builder, "p95", FormatMilliseconds(latency.P95));
        AppendMetric(builder, "p99", FormatMilliseconds(latency.P99));
        AppendMetric(builder, "Maximum", FormatMilliseconds(latency.Maximum));
    }

    private static void AppendServerProcessMetrics(StringBuilder builder, ServerProcessMetricSummary? summary)
    {
        if (summary is null)
        {
            return;
        }

        builder.AppendLine();
        builder.AppendLine("## Server-process metrics");
        builder.AppendLine();
        builder.AppendLine("These values apply to the monitored server process, not the whole machine.");
        builder.AppendLine();
        AppendMetricTableHeader(builder);

        AppendMetric(builder, "Sample count", FormatInteger(summary.SampleCount));
        AppendMetric(builder, "Average process CPU", FormatPercent(summary.AverageCpuPercent));
        AppendMetric(builder, "Peak process CPU", FormatPercent(summary.PeakCpuPercent));
        AppendMetric(builder, "Average private memory", FormatMegabytes(summary.AveragePrivateMemoryMb));
        AppendMetric(builder, "Peak private memory", FormatMegabytes(summary.PeakPrivateMemoryMb));
        AppendMetric(builder, "Average working-set memory", FormatMegabytes(summary.AverageWorkingSetMemoryMb));
        AppendMetric(builder, "Peak working-set memory", FormatMegabytes(summary.PeakWorkingSetMemoryMb));
        AppendMetric(builder, "Average thread count", FormatNumber(summary.AverageThreadCount));
        AppendMetric(builder, "Peak thread count", FormatInteger(summary.PeakThreadCount));
        AppendMetric(builder, "Process uptime at first sample", FormatDuration(summary.FirstSampleProcessUptime));
        AppendMetric(builder, "Process uptime at last sample", FormatDuration(summary.LastSampleProcessUptime));

        builder.AppendLine();
        builder.AppendLine(
            "CPU is normalised across all logical processors. " +
            "Private memory and working-set memory are different measurements " +
            "and should be interpreted separately.");
    }

    private static void AppendMetricTableHeader(StringBuilder builder, string firstColumnName = "Metric")
    {
        builder.AppendLine($"| {firstColumnName} | Value |");
        builder.AppendLine("|---|---:|");
    }

    private static void AppendMetric(StringBuilder builder, string name, string value)
    {
        builder.AppendLine($"| {EscapeTableValue(name)} | {EscapeTableValue(value)} |");
    }

    private static string EscapeTableValue(string value)
    {
        return value
            .Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r\n", "<br>", StringComparison.Ordinal)
            .Replace("\n", "<br>", StringComparison.Ordinal)
            .Replace("\r", "<br>", StringComparison.Ordinal);
    }

    private static string FormatMilliseconds(TimeSpan value) =>
        FormattableString.Invariant($"{value.TotalMilliseconds:F2} ms");

    private static string FormatDuration(TimeSpan value) =>
        FormattableString.Invariant($"{value.TotalSeconds:F2} seconds");

    private static string FormatPercent(double value) =>
        FormattableString.Invariant($"{value:F2}%");

    private static string FormatMegabytes(double value) =>
        FormattableString.Invariant($"{value:F2} MB");

    private static string FormatNumber(double value) =>
        FormattableString.Invariant($"{value:F2}");

    private static string FormatInteger(int value) =>
        value.ToString(CultureInfo.InvariantCulture);
}