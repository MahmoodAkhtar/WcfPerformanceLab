namespace WcfPerformanceLab.Performance.Tests;

/// <summary>
/// Identifies the files written for one completed benchmark run.
/// </summary>
/// <param name="MarkdownReportPath">
/// The full path of the Markdown summary report, or <see langword="null"/>
/// when the report was not requested.
/// </param>
/// <param name="CsvReportPath">
/// The full path of the CSV summary report, or <see langword="null"/>
/// when the report was not requested.
/// </param>
/// <param name="JsonResultPath">
/// The full path of the complete JSON benchmark result, or
/// <see langword="null"/> when the result was not requested.
/// </param>
/// <param name="RequestTimingsPath">
/// The full path of the raw request timings CSV file, or
/// <see langword="null"/> when the file was not requested.
/// </param>
/// <param name="ServerProcessMetricSamplesPath">
/// The full path of the raw server-process metric samples CSV file, or
/// <see langword="null"/> when the file was not requested.
/// </param>
internal sealed record BenchmarkFiles(
    string? MarkdownReportPath,
    string? CsvReportPath,
    string? JsonResultPath,
    string? RequestTimingsPath,
    string? ServerProcessMetricSamplesPath);