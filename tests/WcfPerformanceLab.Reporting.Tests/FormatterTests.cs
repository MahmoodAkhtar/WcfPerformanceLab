using System.Text.Json;
using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Metrics;
using WcfPerformanceLab.Reporting;

namespace WcfPerformanceLab.Reporting.Tests;

public sealed class FormatterTests
{
    [Fact]
    public void Markdown_report_includes_sections_for_metadata_workload_outcomes_latency_and_server_metrics()
    {
        var markdown = MarkdownReportFormatter.Format(CreateResult());

        Assert.Contains("# Legacy WCF benchmark report", markdown);
        Assert.Contains("## Run overview", markdown);
        Assert.Contains("| Target | Legacy WCF |", markdown);
        Assert.Contains("| Notes | baseline \\| candidate<br>second line |", markdown);
        Assert.Contains("## Workload", markdown);
        Assert.Contains("| Concurrency | 4 workers |", markdown);
        Assert.Contains("## Request outcomes", markdown);
        Assert.Contains("| Successful requests/sec | 1.50 |", markdown);
        Assert.Contains("## Successful-request latency", markdown);
        Assert.Contains("| p99 | 45.00 ms |", markdown);
        Assert.Contains("## Server-process metrics", markdown);
        Assert.Contains("| Peak process CPU | 25.00% |", markdown);
    }

    [Fact]
    public void Markdown_report_omits_optional_notes_and_server_metrics_when_absent()
    {
        var markdown = MarkdownReportFormatter.Format(CreateResult() with
        {
            Metadata = CreateMetadata(notes: " "),
            ServerMetricSummary = null
        });

        Assert.DoesNotContain("| Notes |", markdown);
        Assert.DoesNotContain("## Server-process metrics", markdown);
    }

    [Fact]
    public void Csv_report_escapes_values_and_formats_numeric_units()
    {
        var csv = CsvReportFormatter.Format(CreateResult());

        Assert.StartsWith("section,metric,value", csv);
        Assert.Contains("Run overview,Target,Legacy WCF", csv);
        Assert.Contains("Run overview,Notes,\"baseline | candidate", csv);
        Assert.Contains("Workload,Actual measured duration,2.00 seconds", csv);
        Assert.Contains("Request outcomes,Successful requests/sec,1.50", csv);
        Assert.Contains("Successful-request latency,Average,20.00 ms", csv);
        Assert.Contains("Server-process metrics,Average working-set memory,128.00 MB", csv);
    }

    [Fact]
    public void Json_result_uses_web_property_names_and_includes_computed_throughput()
    {
        var json = JsonResultFormatter.Format(CreateResult());

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Contains(Environment.NewLine, json);
        Assert.Equal("Legacy WCF", root.GetProperty("metadata").GetProperty("targetName").GetString());
        Assert.Equal("GetCustomer", root.GetProperty("scenario").GetProperty("name").GetString());
        Assert.Equal(3, root.GetProperty("totalRequestsAttempted").GetInt32());
        Assert.Equal(1.5, root.GetProperty("requestsPerSecond").GetDouble());
        Assert.Equal("InvalidOperationException", root.GetProperty("requestTimings")[1].GetProperty("errorType").GetString());
    }

    [Fact]
    public void Request_timings_csv_orders_rows_chronologically_and_escapes_error_details()
    {
        var startedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero);

        var csv = RequestTimingsCsvFormatter.Format(
        [
            RequestTiming.Failure(startedAt.AddSeconds(2), TimeSpan.FromMilliseconds(20), new InvalidOperationException("bad, \"response\"")),
            RequestTiming.Success(startedAt, TimeSpan.FromMilliseconds(10)),
            RequestTiming.Timeout(startedAt.AddSeconds(1), TimeSpan.FromMilliseconds(30), new OperationCanceledException("deadline"))
        ]);

        var lines = csv.TrimEnd().Split(Environment.NewLine);
        Assert.Equal("sequence,started_at_utc,elapsed_ms,outcome,error_type,error_message", lines[0]);
        Assert.Contains(",10.00,Successful,,", lines[1]);
        Assert.Contains(",30.00,TimedOut,OperationCanceledException,deadline", lines[2]);
        Assert.EndsWith(",20.00,Failed,InvalidOperationException,\"bad, \"\"response\"\"\"", lines[3]);
    }

    [Fact]
    public void Server_metric_samples_csv_orders_rows_chronologically()
    {
        var csv = ServerProcessMetricSamplesCsvFormatter.Format(
        [
            Sample("2026-07-12T10:00:02Z", cpu: 20, privateMemory: 80, workingSet: 120, threads: 10, uptime: TimeSpan.FromSeconds(12)),
            Sample("2026-07-12T10:00:01Z", cpu: 10, privateMemory: 70, workingSet: 110, threads: 9, uptime: TimeSpan.FromSeconds(11))
        ]);

        var lines = csv.TrimEnd().Split(Environment.NewLine);
        Assert.Equal("sequence,timestamp_utc,process_cpu_percent,private_memory_mb,working_set_memory_mb,thread_count,process_uptime_seconds", lines[0]);
        Assert.Contains("2026-07-12T10:00:01.0000000+00:00,10.00,70.00,110.00,9,11.00", lines[1]);
        Assert.Contains("2026-07-12T10:00:02.0000000+00:00,20.00,80.00,120.00,10,12.00", lines[2]);
    }

    [Fact]
    public void Formatters_reject_null_inputs()
    {
        Assert.Throws<ArgumentNullException>(() => MarkdownReportFormatter.Format(null!));
        Assert.Throws<ArgumentNullException>(() => CsvReportFormatter.Format(null!));
        Assert.Throws<ArgumentNullException>(() => JsonResultFormatter.Format(null!));
        Assert.Throws<ArgumentNullException>(() => RequestTimingsCsvFormatter.Format(null!));
        Assert.Throws<ArgumentNullException>(() => ServerProcessMetricSamplesCsvFormatter.Format(null!));
    }

    private static BenchmarkRunResult CreateResult()
    {
        var startedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero);

        return new BenchmarkRunResult
        {
            Metadata = CreateMetadata("baseline | candidate\nsecond line"),
            Scenario = new BenchmarkScenario
            {
                Name = "GetCustomer",
                Concurrency = 4,
                Duration = TimeSpan.FromSeconds(10),
                WarmupDuration = TimeSpan.FromSeconds(1),
                Timeout = TimeSpan.FromSeconds(2)
            },
            Latency = new LatencySummary(
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(20),
                TimeSpan.FromMilliseconds(20),
                TimeSpan.FromMilliseconds(45),
                TimeSpan.FromMilliseconds(45),
                TimeSpan.FromMilliseconds(45)),
            TotalRequestsAttempted = 3,
            SuccessfulRequests = 3,
            FailedRequests = 0,
            TimedOutRequests = 0,
            ActualDuration = TimeSpan.FromSeconds(2),
            RequestTimings =
            [
                RequestTiming.Success(startedAt, TimeSpan.FromMilliseconds(10)),
                RequestTiming.Failure(startedAt.AddMilliseconds(20), TimeSpan.FromMilliseconds(20), new InvalidOperationException("bad response")),
                RequestTiming.Timeout(startedAt.AddMilliseconds(40), TimeSpan.FromMilliseconds(45), new OperationCanceledException("deadline"))
            ],
            ServerMetricSummary = new ServerProcessMetricSummary(
                2,
                12.5,
                25,
                96,
                120,
                128,
                160,
                20,
                24,
                TimeSpan.FromMinutes(5),
                TimeSpan.FromMinutes(6)),
            ServerMetricSamples =
            [
                Sample("2026-07-12T10:00:00Z", cpu: 12.5, privateMemory: 96, workingSet: 128, threads: 20, uptime: TimeSpan.FromMinutes(5))
            ]
        };
    }

    private static BenchmarkRunMetadata CreateMetadata(string? notes = null)
    {
        return new BenchmarkRunMetadata
        {
            TargetName = "Legacy WCF",
            HostingStack = "System.ServiceModel",
            TargetFramework = "net48",
            Binding = "basicHttpBinding",
            ContractStrategy = "shared contract assembly",
            StartedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero),
            MachineName = "build-agent",
            Notes = notes
        };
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
            DateTimeOffset.Parse(timestamp, null, System.Globalization.DateTimeStyles.AssumeUniversal),
            cpu,
            privateMemory,
            workingSet,
            threads,
            uptime);
    }
}
