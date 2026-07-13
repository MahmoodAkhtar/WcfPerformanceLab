using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Performance.Tests;

public sealed class BenchmarkFileWriterTests : IDisposable
{
    private readonly string _temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        "WcfPerformanceLab.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task WriteAsync_writes_every_selected_file_with_timestamped_names()
    {
        var writer = new BenchmarkFileWriter(
            _temporaryDirectory,
            new BenchmarkFilesOptions
            {
                WriteMarkdownReport = true,
                WriteCsvReport = true,
                WriteJsonResult = true,
                WriteRequestTimings = true,
                WriteServerProcessMetricSamples = true
            });

        var files = await writer.WriteAsync(CreateResult(), "CustomerBenchmark");

        var expectedBaseName = Path.Combine(_temporaryDirectory, "CustomerBenchmark_20260712T100000Z");
        Assert.Equal($"{expectedBaseName}.md", files.MarkdownReportPath);
        Assert.Equal($"{expectedBaseName}.csv", files.CsvReportPath);
        Assert.Equal($"{expectedBaseName}.json", files.JsonResultPath);
        Assert.Equal($"{expectedBaseName}_RequestTimings.csv", files.RequestTimingsPath);
        Assert.Equal($"{expectedBaseName}_ServerProcessMetricSamples.csv", files.ServerProcessMetricSamplesPath);

        Assert.NotNull(files.MarkdownReportPath);
        Assert.NotNull(files.CsvReportPath);
        Assert.NotNull(files.JsonResultPath);
        Assert.NotNull(files.RequestTimingsPath);
        Assert.NotNull(files.ServerProcessMetricSamplesPath);
        Assert.Contains("# Legacy WCF benchmark report", await File.ReadAllTextAsync(files.MarkdownReportPath));
        Assert.Contains("Run overview,Target,Legacy WCF", await File.ReadAllTextAsync(files.CsvReportPath));
        Assert.Contains("\"targetName\": \"Legacy WCF\"", await File.ReadAllTextAsync(files.JsonResultPath));
        Assert.Contains("sequence,started_at_utc,elapsed_ms,outcome,error_type,error_message", await File.ReadAllTextAsync(files.RequestTimingsPath));
        Assert.Contains("sequence,timestamp_utc,process_cpu_percent", await File.ReadAllTextAsync(files.ServerProcessMetricSamplesPath));
    }

    [Fact]
    public async Task WriteAsync_writes_only_enabled_outputs()
    {
        var writer = new BenchmarkFileWriter(
            _temporaryDirectory,
            new BenchmarkFilesOptions
            {
                WriteMarkdownReport = false,
                WriteCsvReport = true,
                WriteJsonResult = false,
                WriteRequestTimings = true,
                WriteServerProcessMetricSamples = false
            });

        var files = await writer.WriteAsync(CreateResult(), "CsvOutputs");

        Assert.Null(files.MarkdownReportPath);
        Assert.NotNull(files.CsvReportPath);
        Assert.Null(files.JsonResultPath);
        Assert.NotNull(files.RequestTimingsPath);
        Assert.Null(files.ServerProcessMetricSamplesPath);
        Assert.Equal(2, Directory.EnumerateFiles(_temporaryDirectory).Count());
    }

    [Fact]
    public async Task WriteAsync_creates_output_directory_when_it_does_not_exist()
    {
        var writer = new BenchmarkFileWriter(
            _temporaryDirectory,
            new BenchmarkFilesOptions { WriteMarkdownReport = true });

        var files = await writer.WriteAsync(CreateResult(), "CreateDirectory");

        Assert.True(Directory.Exists(_temporaryDirectory));
        Assert.True(File.Exists(files.MarkdownReportPath));
    }

    [Fact]
    public async Task WriteAsync_rejects_invalid_arguments()
    {
        Assert.Throws<ArgumentException>(() => new BenchmarkFileWriter(""));

        var writer = new BenchmarkFileWriter(_temporaryDirectory);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            writer.WriteAsync(null!, "Benchmark"));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            writer.WriteAsync(CreateResult(), " "));
    }

    public void Dispose()
    {
        if (Directory.Exists(_temporaryDirectory))
        {
            Directory.Delete(_temporaryDirectory, recursive: true);
        }
    }

    private static BenchmarkRunResult CreateResult()
    {
        var startedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero);

        return new BenchmarkRunResult
        {
            Metadata = new BenchmarkRunMetadata
            {
                TargetName = "Legacy WCF",
                HostingStack = "System.ServiceModel",
                TargetFramework = "net48",
                Binding = "basicHttpBinding",
                ContractStrategy = "shared contract assembly",
                StartedAt = startedAt,
                MachineName = "build-agent"
            },
            Scenario = new BenchmarkScenario
            {
                Name = "GetCustomer",
                Concurrency = 1,
                Duration = TimeSpan.FromSeconds(1),
                WarmupDuration = TimeSpan.Zero,
                Timeout = TimeSpan.FromSeconds(1)
            },
            Latency = new LatencySummary(
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10)),
            TotalRequestsAttempted = 1,
            SuccessfulRequests = 1,
            FailedRequests = 0,
            TimedOutRequests = 0,
            ActualDuration = TimeSpan.FromSeconds(1),
            RequestTimings =
            [
                RequestTiming.Success(startedAt, TimeSpan.FromMilliseconds(10))
            ],
            ServerMetricSummary = new ServerProcessMetricSummary(
                1,
                12.5,
                12.5,
                96,
                96,
                128,
                128,
                20,
                20,
                TimeSpan.FromMinutes(5),
                TimeSpan.FromMinutes(5)),
            ServerMetricSamples =
            [
                new ServerProcessMetricSample(
                    startedAt,
                    ProcessCpuPercent: 12.5,
                    PrivateMemoryMb: 96,
                    WorkingSetMemoryMb: 128,
                    ThreadCount: 20,
                    ProcessUptime: TimeSpan.FromMinutes(5))
            ]
        };
    }
}
