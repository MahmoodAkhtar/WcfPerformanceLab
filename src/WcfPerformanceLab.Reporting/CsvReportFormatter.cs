using System.Globalization;
using System.Text;
using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Reporting;

public static class CsvReportFormatter
{
    public static string Format(BenchmarkRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var builder = new StringBuilder();

        AppendHeader(builder);
        AppendRunOverview(builder, result.Metadata);
        AppendWorkload(builder, result.Scenario, result.ActualDuration);
        AppendRequestOutcomes(builder, result);
        AppendLatency(builder, result.Latency);
        AppendServerProcessMetrics(builder, result.ServerMetricSummary);

        return builder.ToString();
    }

    private static void AppendHeader(StringBuilder builder)
    {
        builder.AppendLine("section,metric,value");
    }

    private static void AppendRunOverview(StringBuilder builder, BenchmarkRunMetadata metadata)
    {
        AppendMetric(builder, "Run overview", "Target", metadata.TargetName);
        AppendMetric(builder, "Run overview", "Hosting stack", metadata.HostingStack);
        AppendMetric(builder, "Run overview", "Target framework", metadata.TargetFramework);
        AppendMetric(builder, "Run overview", "Binding", metadata.Binding);
        AppendMetric(builder, "Run overview", "Contract strategy", metadata.ContractStrategy);
        AppendMetric(builder, "Run overview", "Started at", $"{metadata.StartedAt:O}");
        AppendMetric(builder, "Run overview", "Machine", metadata.MachineName);

        if (!string.IsNullOrWhiteSpace(metadata.Notes))
        {
            AppendMetric(builder, "Run overview", "Notes", metadata.Notes);
        }
    }

    private static void AppendWorkload(StringBuilder builder, BenchmarkScenario scenario, TimeSpan actualDuration)
    {
        AppendMetric(builder, "Workload", "Scenario", scenario.Name);
        AppendMetric(builder, "Workload", "Concurrency", $"{FormatInteger(scenario.Concurrency)} workers");
        AppendMetric(builder, "Workload", "Warm-up duration", FormatDuration(scenario.WarmupDuration));
        AppendMetric(builder, "Workload", "Configured measured duration", FormatDuration(scenario.Duration));
        AppendMetric(builder, "Workload", "Actual measured duration", FormatDuration(actualDuration));
        AppendMetric(builder, "Workload", "Request timeout", FormatDuration(scenario.Timeout));
    }

    private static void AppendRequestOutcomes(StringBuilder builder, BenchmarkRunResult result)
    {
        AppendMetric(builder, "Request outcomes", "Requests attempted", FormatInteger(result.TotalRequestsAttempted));
        AppendMetric(builder, "Request outcomes", "Successful requests", FormatInteger(result.SuccessfulRequests));
        AppendMetric(builder, "Request outcomes", "Failed requests", FormatInteger(result.FailedRequests));
        AppendMetric(builder, "Request outcomes", "Timed-out requests", FormatInteger(result.TimedOutRequests));
        AppendMetric(builder, "Request outcomes", "Successful requests/sec", FormatNumber(result.RequestsPerSecond));
    }

    private static void AppendLatency(StringBuilder builder, LatencySummary latency)
    {
        AppendMetric(
            builder,
            "Successful-request latency",
            "Note",
            "Latency values include successful requests only.");

        AppendMetric(builder, "Successful-request latency", "Minimum", FormatMilliseconds(latency.Minimum));
        AppendMetric(builder, "Successful-request latency", "Average", FormatMilliseconds(latency.Average));
        AppendMetric(builder, "Successful-request latency", "p50", FormatMilliseconds(latency.P50));
        AppendMetric(builder, "Successful-request latency", "p95", FormatMilliseconds(latency.P95));
        AppendMetric(builder, "Successful-request latency", "p99", FormatMilliseconds(latency.P99));
        AppendMetric(builder, "Successful-request latency", "Maximum", FormatMilliseconds(latency.Maximum));
    }

    private static void AppendServerProcessMetrics(StringBuilder builder, ServerProcessMetricSummary? summary)
    {
        if (summary is null)
        {
            return;
        }

        AppendMetric(
            builder,
            "Server-process metrics",
            "Note",
            "These values apply to the monitored server process, not the whole machine.");

        AppendMetric(builder, "Server-process metrics", "Sample count", FormatInteger(summary.SampleCount));
        AppendMetric(builder, "Server-process metrics", "Average process CPU", FormatPercent(summary.AverageCpuPercent));
        AppendMetric(builder, "Server-process metrics", "Peak process CPU", FormatPercent(summary.PeakCpuPercent));
        AppendMetric(builder, "Server-process metrics", "Average private memory", FormatMegabytes(summary.AveragePrivateMemoryMb));
        AppendMetric(builder, "Server-process metrics", "Peak private memory", FormatMegabytes(summary.PeakPrivateMemoryMb));
        AppendMetric(builder, "Server-process metrics", "Average working-set memory", FormatMegabytes(summary.AverageWorkingSetMemoryMb));
        AppendMetric(builder, "Server-process metrics", "Peak working-set memory", FormatMegabytes(summary.PeakWorkingSetMemoryMb));
        AppendMetric(builder, "Server-process metrics", "Average thread count", FormatNumber(summary.AverageThreadCount));
        AppendMetric(builder, "Server-process metrics", "Peak thread count", FormatInteger(summary.PeakThreadCount));
        AppendMetric(builder, "Server-process metrics", "Process uptime at first sample", FormatDuration(summary.FirstSampleProcessUptime));
        AppendMetric(builder, "Server-process metrics", "Process uptime at last sample", FormatDuration(summary.LastSampleProcessUptime));

        AppendMetric(
            builder,
            "Server-process metrics",
            "Note",
            "CPU is normalised across all logical processors. Private memory and working-set memory are different measurements and should be interpreted separately.");
    }

    private static void AppendMetric(StringBuilder builder, string section, string name, string value)
    {
        builder
            .Append(Escape(section)).Append(',')
            .Append(Escape(name)).Append(',')
            .AppendLine(Escape(value));
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (!value.Contains(',') &&
            !value.Contains('"') &&
            !value.Contains('\r') &&
            !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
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