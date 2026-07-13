namespace WcfPerformanceLab.Performance.Tests;

/// <summary>
/// Selects the files to write for a completed benchmark run.
/// </summary>
internal sealed record BenchmarkFilesOptions
{
    /// <summary>
    /// Gets a value indicating whether to write the human-readable Markdown
    /// summary report.
    /// </summary>
    public bool WriteMarkdownReport { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether to write the CSV summary report.
    /// </summary>
    public bool WriteCsvReport { get; init; }

    /// <summary>
    /// Gets a value indicating whether to write the complete benchmark result
    /// as JSON.
    /// </summary>
    public bool WriteJsonResult { get; init; }

    /// <summary>
    /// Gets a value indicating whether to write the raw request timings as a
    /// separate CSV file.
    /// </summary>
    public bool WriteRequestTimings { get; init; }

    /// <summary>
    /// Gets a value indicating whether to write the raw server-process metric
    /// samples as a separate CSV file.
    /// </summary>
    public bool WriteServerProcessMetricSamples { get; init; }
}