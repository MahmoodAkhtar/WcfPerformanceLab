using System.Diagnostics;

namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Collects operating-system metrics from a locally running external process.
/// </summary>
public sealed class ServerProcessMetricCollector : IServerProcessMetricCollector
{
    private const double BytesPerMegabyte = 1024d * 1024d;

    /// <inheritdoc />
    public async Task<IReadOnlyList<ServerProcessMetricSample>> CollectAsync(
        string processName,
        ServerProcessMetricOptions options,
        CancellationToken cancellationToken = default)
    {
        ValidateArguments(processName, options);

        using var process = FindSingleProcess(processName);

        var samples = new List<ServerProcessMetricSample>();

        process.Refresh();

        var previousObservationTimestamp = Stopwatch.GetTimestamp();
        var previousProcessorTime = process.TotalProcessorTime;

        try
        {
            while (true)
            {
                await Task.Delay(options.SamplingInterval, cancellationToken)
                    .ConfigureAwait(false);

                process.Refresh();

                if (process.HasExited)
                {
                    break;
                }

                var timestamp = DateTimeOffset.UtcNow;
                var currentObservationTimestamp = Stopwatch.GetTimestamp();
                var currentProcessorTime = process.TotalProcessorTime;

                var elapsedWallTime = Stopwatch.GetElapsedTime(previousObservationTimestamp, currentObservationTimestamp);
                var processorTimeUsed = currentProcessorTime - previousProcessorTime;
                var processCpuPercent = CalculateCpuPercent(processorTimeUsed, elapsedWallTime); 
                var privateMemoryMb = process.PrivateMemorySize64 / BytesPerMegabyte;
                var workingSetMemoryMb = process.WorkingSet64 / BytesPerMegabyte;
                var processUptime = timestamp - process.StartTime.ToUniversalTime();

                samples.Add(new ServerProcessMetricSample(
                    Timestamp: timestamp,
                    ProcessCpuPercent: processCpuPercent,
                    PrivateMemoryMb: privateMemoryMb,
                    WorkingSetMemoryMb: workingSetMemoryMb,
                    ThreadCount: process.Threads.Count,
                    ProcessUptime: processUptime));

                previousObservationTimestamp = currentObservationTimestamp;
                previousProcessorTime = currentProcessorTime;
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is the expected way for BenchmarkRunner to stop
            // metric collection after the measured benchmark phase finishes.
        }
        catch (InvalidOperationException) when (process.HasExited)
        {
            // The process exited between observations. Return the samples that
            // were collected while it was running.
        }

        return samples;
    }

    private static void ValidateArguments(
        string processName,
        ServerProcessMetricOptions options)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            throw new ArgumentException(
                "A server process name must be provided.",
                nameof(processName));
        }

        ArgumentNullException.ThrowIfNull(options);

        if (options.SamplingInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SamplingInterval,
                "The server process metric sampling interval must be greater than zero.");
        }
    }

    private static Process FindSingleProcess(string configuredProcessName)
    {
        var processName =
            Path.GetFileNameWithoutExtension(configuredProcessName.Trim());

        var matchingProcesses = Process.GetProcessesByName(processName);

        if (matchingProcesses.Length == 0)
        {
            throw new InvalidOperationException(
                $"No running process named '{processName}' was found.");
        }

        if (matchingProcesses.Length == 1)
        {
            return matchingProcesses[0];
        }

        foreach (var process in matchingProcesses)
        {
            process.Dispose();
        }

        throw new InvalidOperationException(
            $"More than one running process named '{processName}' was found. " +
            "Stop the additional instances before running the benchmark.");
    }

    private static double CalculateCpuPercent(
        TimeSpan processorTimeUsed,
        TimeSpan elapsedWallTime)
    {
        if (processorTimeUsed <= TimeSpan.Zero ||
            elapsedWallTime <= TimeSpan.Zero)
        {
            return 0;
        }

        var cpuPercent =
            processorTimeUsed.TotalMilliseconds /
            elapsedWallTime.TotalMilliseconds /
            Environment.ProcessorCount *
            100d;

        return Math.Clamp(cpuPercent, 0d, 100d);
    }
}