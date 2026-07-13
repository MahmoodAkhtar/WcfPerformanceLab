using System.Globalization;
using System.Text;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Reporting;

/// <summary>
/// Formats raw server-process metric samples as CSV with one row per sample.
/// </summary>
public static class ServerProcessMetricSamplesCsvFormatter
{
    /// <summary>
    /// Formats the supplied server-process metric samples as chronological CSV
    /// rows.
    /// </summary>
    /// <param name="samples">
    /// The raw server-process metric samples collected during the measured
    /// benchmark phase.
    /// </param>
    /// <returns>
    /// CSV content containing one row for each server-process metric sample.
    /// </returns>
    public static string Format(
        IReadOnlyList<ServerProcessMetricSample> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);

        var builder = new StringBuilder();

        builder.AppendLine(
            "sequence,timestamp_utc,process_cpu_percent,private_memory_mb," +
            "working_set_memory_mb,thread_count,process_uptime_seconds");

        var orderedSamples = samples
            .Select(static (sample, originalIndex) => new
            {
                Sample = sample,
                OriginalIndex = originalIndex
            })
            .OrderBy(static item => item.Sample.Timestamp)
            .ThenBy(static item => item.OriginalIndex)
            .Select(static item => item.Sample);

        var sequence = 1;

        foreach (var sample in orderedSamples)
        {
            AppendRow(builder, sequence, sample);
            sequence++;
        }

        return builder.ToString();
    }

    private static void AppendRow(
        StringBuilder builder,
        int sequence,
        ServerProcessMetricSample sample)
    {
        builder
            .Append(FormatInteger(sequence))
            .Append(',')
            .Append(FormatTimestamp(sample.Timestamp))
            .Append(',')
            .Append(FormatNumber(sample.ProcessCpuPercent))
            .Append(',')
            .Append(FormatNumber(sample.PrivateMemoryMb))
            .Append(',')
            .Append(FormatNumber(sample.WorkingSetMemoryMb))
            .Append(',')
            .Append(FormatInteger(sample.ThreadCount))
            .Append(',')
            .AppendLine(FormatNumber(sample.ProcessUptime.TotalSeconds));
    }

    private static string FormatTimestamp(DateTimeOffset value)
    {
        return value
            .ToUniversalTime()
            .ToString("O", CultureInfo.InvariantCulture);
    }

    private static string FormatNumber(double value)
    {
        return value.ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatInteger(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}