using System.Globalization;
using System.Text;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Reporting;

/// <summary>
/// Formats raw request timings as CSV with one row per measured request
/// attempt.
/// </summary>
public static class RequestTimingsCsvFormatter
{
    /// <summary>
    /// Formats the supplied request timings as chronological CSV rows.
    /// </summary>
    /// <param name="requestTimings">
    /// The raw request timings collected during the measured benchmark phase.
    /// </param>
    /// <returns>
    /// CSV content containing one row for each request attempt.
    /// </returns>
    public static string Format(
        IReadOnlyList<RequestTiming> requestTimings)
    {
        ArgumentNullException.ThrowIfNull(requestTimings);

        var builder = new StringBuilder();

        builder.AppendLine("sequence,started_at_utc,elapsed_ms,outcome,error_type,error_message");

        var orderedTimings = requestTimings
            .Select(static (timing, originalIndex) => new
            {
                Timing = timing,
                OriginalIndex = originalIndex
            })
            .OrderBy(static item => item.Timing.StartedAt)
            .ThenBy(static item => item.OriginalIndex)
            .Select(static item => item.Timing);

        var sequence = 1;

        foreach (var timing in orderedTimings)
        {
            AppendRow(builder, sequence, timing);
            sequence++;
        }

        return builder.ToString();
    }

    private static void AppendRow(
        StringBuilder builder,
        int sequence,
        RequestTiming timing)
    {
        builder
            .Append(FormatInteger(sequence))
            .Append(',')
            .Append(FormatTimestamp(timing.StartedAt))
            .Append(',')
            .Append(FormatNumber(timing.Elapsed.TotalMilliseconds))
            .Append(',')
            .Append(GetOutcome(timing))
            .Append(',')
            .Append(Escape(timing.ErrorType))
            .Append(',')
            .AppendLine(Escape(timing.ErrorMessage));
    }

    private static string GetOutcome(RequestTiming timing)
    {
        if (timing.IsSuccessful)
        {
            return "Successful";
        }

        if (timing.IsFailed)
        {
            return "Failed";
        }

        if (timing.IsTimedOut)
        {
            return "TimedOut";
        }

        throw new InvalidOperationException(
            "The request timing does not have a recognised outcome.");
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
}