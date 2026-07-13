namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Represents one set of operating-system metrics collected from an external
/// server process during a benchmark run.
/// </summary>
/// <remarks>
/// A sample describes the state and recent CPU activity of the monitored process
/// at a particular point in the measured benchmark phase.
///
/// Memory and thread values are point-in-time snapshots. CPU usage is calculated
/// over the sampling interval immediately preceding <paramref name="Timestamp"/>.
/// </remarks>
/// <param name="Timestamp">
/// The UTC date and time at which the sample was captured.
/// </param>
/// <param name="ProcessCpuPercent">
/// The percentage of the machine's total logical CPU capacity consumed by the
/// monitored process during the sampling interval immediately preceding
/// <paramref name="Timestamp"/>.
///
/// The value is normalised across all logical processors, so:
/// <list type="bullet">
/// <item>
/// <description><c>0</c> means the process consumed no measurable CPU time.</description>
/// </item>
/// <item>
/// <description><c>100</c> means the process consumed the machine's full logical CPU capacity.</description>
/// </item>
/// </list>
///
/// For example, on a machine with eight logical processors, one fully occupied
/// logical processor represents approximately <c>12.5</c> percent.
///
/// This value applies only to the monitored process. It does not represent the
/// overall CPU usage of the machine.
/// </param>
/// <param name="PrivateMemoryMb">
/// The amount of committed memory, in MB, that is private to the monitored process.
///
/// Private memory cannot be shared with other processes and is useful for identifying
/// sustained process memory growth, retention, and differences in memory cost between
/// benchmark targets.
///
/// The value is converted from bytes using the Windows-style convention:
/// <c>1 MB = 1,024 × 1,024 bytes</c>.
/// </param>
/// <param name="WorkingSetMemoryMb">
/// The amount of physical memory, in MB, currently resident in RAM for the monitored process.
///
/// The working set may include both private and shared memory pages. It can increase or
/// decrease as Windows moves pages into or out of physical memory, so it may fluctuate
/// even when the process has not released committed memory.
///
/// The value is converted from bytes using the Windows-style convention:
/// <c>1 MB = 1,024 × 1,024 bytes</c>.
/// </param>
/// <param name="ThreadCount">
/// The number of operating-system threads owned by the monitored process when the
/// sample was captured.
///
/// This value can help identify thread growth or unexpectedly high thread usage, but
/// it does not show whether individual threads are active, blocked, idle, managed,
/// native, or part of the .NET thread pool.
/// </param>
/// <param name="ProcessUptime">
/// The amount of time that has elapsed since the monitored process started.
///
/// This value helps confirm that the same process remained alive throughout the benchmark.
/// A sudden reduction or reset in uptime can indicate that the process restarted.
/// </param>
public sealed record ServerProcessMetricSample(
    DateTimeOffset Timestamp,
    double ProcessCpuPercent,
    double PrivateMemoryMb,
    double WorkingSetMemoryMb,
    int ThreadCount,
    TimeSpan ProcessUptime);
