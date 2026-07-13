namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Represents aggregated operating-system metrics collected from an external
/// server process during the measured phase of a benchmark run.
/// </summary>
/// <param name="SampleCount">
/// The number of process metric samples included in the summary.
/// </param>
/// <param name="AverageCpuPercent">
/// The average percentage of the machine's total logical CPU capacity consumed
/// by the monitored process across all samples.
/// </param>
/// <param name="PeakCpuPercent">
/// The highest percentage of the machine's total logical CPU capacity consumed
/// by the monitored process in any sample.
/// </param>
/// <param name="AveragePrivateMemoryMb">
/// The average amount of private memory used by the monitored process, in MB.
/// </param>
/// <param name="PeakPrivateMemoryMb">
/// The highest amount of private memory used by the monitored process, in MB.
/// </param>
/// <param name="AverageWorkingSetMemoryMb">
/// The average amount of physical memory resident in RAM for the monitored
/// process, in MB.
/// </param>
/// <param name="PeakWorkingSetMemoryMb">
/// The highest amount of physical memory resident in RAM for the monitored
/// process, in MB.
/// </param>
/// <param name="AverageThreadCount">
/// The average number of operating-system threads owned by the monitored
/// process across all samples.
/// </param>
/// <param name="PeakThreadCount">
/// The highest number of operating-system threads observed in any sample.
/// </param>
/// <param name="FirstSampleProcessUptime">
/// The process uptime recorded by the first metric sample.
/// </param>
/// <param name="LastSampleProcessUptime">
/// The process uptime recorded by the final metric sample.
/// </param>
public sealed record ServerProcessMetricSummary(
    int SampleCount,
    double AverageCpuPercent,
    double PeakCpuPercent,
    double AveragePrivateMemoryMb,
    double PeakPrivateMemoryMb,
    double AverageWorkingSetMemoryMb,
    double PeakWorkingSetMemoryMb,
    double AverageThreadCount,
    int PeakThreadCount,
    TimeSpan FirstSampleProcessUptime,
    TimeSpan LastSampleProcessUptime);