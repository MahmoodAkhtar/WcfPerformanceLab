using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Reporting;

namespace WcfPerformanceLab.Performance.Tests;

/// <summary>
/// Writes the selected files for a completed benchmark run.
/// </summary>
internal sealed class BenchmarkFileWriter
{
    private const string RequestTimingsFileSuffix = "RequestTimings";
    private const string ServerProcessMetricSamplesFileSuffix = "ServerProcessMetricSamples";

    private readonly string _outputDirectory;
    private readonly BenchmarkFilesOptions _options;

    public BenchmarkFileWriter(
        string outputDirectory,
        BenchmarkFilesOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

        _outputDirectory = outputDirectory;
        _options = options ?? new BenchmarkFilesOptions();
    }

    public async Task<BenchmarkFiles> WriteAsync(
        BenchmarkRunResult result,
        string testMethodName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentException.ThrowIfNullOrWhiteSpace(testMethodName);

        Directory.CreateDirectory(_outputDirectory);

        var baseName = CreateBaseName(testMethodName, result.Metadata.StartedAt);

        var markdownReportPath = _options.WriteMarkdownReport ? CreatePath(baseName, ".md") : null;
        var csvReportPath = _options.WriteCsvReport ? CreatePath(baseName, ".csv") : null;
        var jsonResultPath = _options.WriteJsonResult ? CreatePath(baseName, ".json") : null;
        var requestTimingsPath = _options.WriteRequestTimings ? CreatePath(baseName, RequestTimingsFileSuffix, ".csv") : null;
        var serverProcessMetricSamplesPath = _options.WriteServerProcessMetricSamples ? CreatePath(baseName, ServerProcessMetricSamplesFileSuffix, ".csv") : null;

        if (markdownReportPath is not null)
        {
            await File.WriteAllTextAsync(markdownReportPath, MarkdownReportFormatter.Format(result), cancellationToken);
        }

        if (csvReportPath is not null)
        {
            await File.WriteAllTextAsync(csvReportPath, CsvReportFormatter.Format(result), cancellationToken);
        }

        if (jsonResultPath is not null)
        {
            await File.WriteAllTextAsync(jsonResultPath, JsonResultFormatter.Format(result), cancellationToken);
        }

        if (requestTimingsPath is not null)
        {
            await File.WriteAllTextAsync(requestTimingsPath, RequestTimingsCsvFormatter.Format(result.RequestTimings), cancellationToken);
        }

        if (serverProcessMetricSamplesPath is not null)
        {
            await File.WriteAllTextAsync(serverProcessMetricSamplesPath, ServerProcessMetricSamplesCsvFormatter.Format(result.ServerMetricSamples), cancellationToken);
        }

        return new BenchmarkFiles(
            MarkdownReportPath: markdownReportPath,
            CsvReportPath: csvReportPath,
            JsonResultPath: jsonResultPath,
            RequestTimingsPath: requestTimingsPath,
            ServerProcessMetricSamplesPath: serverProcessMetricSamplesPath);
    }

    private string CreatePath(string baseName, string extension)
    {
        return Path.Combine(_outputDirectory, $"{baseName}{extension}");
    }

    private string CreatePath(string baseName, string fileSuffix, string extension)
    {
        return CreatePath(baseName, $"_{fileSuffix}{extension}");
    }

    private static string CreateBaseName(string testMethodName, DateTimeOffset startedAt)
    {
        return FormattableString.Invariant($"{testMethodName}_{startedAt.UtcDateTime:yyyyMMdd'T'HHmmss'Z'}");
    }
}
