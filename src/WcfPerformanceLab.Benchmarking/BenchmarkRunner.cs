using System.Collections.Concurrent;
using System.Diagnostics;
using WcfPerformanceLab.Metrics;

namespace WcfPerformanceLab.Benchmarking;

public sealed class BenchmarkRunner
{
    private readonly IBenchmarkOperationInvoker _operationInvoker;
    private readonly IServerProcessMetricCollector? _serverProcessMetricCollector;

    public BenchmarkRunner(
        IBenchmarkOperationInvoker operationInvoker,
        IServerProcessMetricCollector? serverProcessMetricCollector = null)
    {
        _operationInvoker = operationInvoker ?? throw new ArgumentNullException(nameof(operationInvoker));
        _serverProcessMetricCollector = serverProcessMetricCollector;
    }

    public async Task<BenchmarkRunResult> RunAsync(
        BenchmarkRunRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateScenario(request.Scenario);
        ValidateServerMetrics(request);

        await RunWarmupPhaseAsync(request.Scenario, cancellationToken).ConfigureAwait(false);

        using var metricCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var metricCollectionTask = StartMetricCollectionAsync(request, metricCancellation.Token);
        var stopwatch = Stopwatch.StartNew();

        IReadOnlyList<RequestTiming> timings;

        try
        {
            timings = await RunMeasuredPhaseAsync(request.Scenario, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            stopwatch.Stop();
            await metricCancellation.CancelAsync().ConfigureAwait(false);
        }

        var serverMetricSamples = await metricCollectionTask.ConfigureAwait(false);

        return CreateResult(request, timings, serverMetricSamples, stopwatch.Elapsed);
    }

    private static void ValidateScenario(BenchmarkScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        if (string.IsNullOrWhiteSpace(scenario.Name))
        {
            throw new ArgumentException("Scenario name must be provided.", nameof(scenario));
        }

        if (scenario.Concurrency <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scenario),
                "Scenario concurrency must be greater than zero.");
        }

        if (scenario.Duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scenario),
                "Scenario duration must not be negative.");
        }

        if (scenario.WarmupDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scenario),
                "Scenario warm-up duration must not be negative.");
        }

        if (scenario.Timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scenario),
                "Scenario timeout must be greater than zero.");
        }
    }

    private void ValidateServerMetrics(BenchmarkRunRequest request)
    {
        if (request.ServerMetricOptions is null)
        {
            return;
        }

        if (_serverProcessMetricCollector is null)
        {
            throw new InvalidOperationException(
                $"Server process metric collection was requested, but no {nameof(IServerProcessMetricCollector)} was supplied.");
        }

        if (string.IsNullOrWhiteSpace(request.Target.ProcessName))
        {
            throw new InvalidOperationException(
                $"Target '{request.Target.Name}' does not specify a process name for server metric collection.");
        }
    }

    private Task<IReadOnlyList<ServerProcessMetricSample>> StartMetricCollectionAsync(
        BenchmarkRunRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ServerMetricOptions is null)
        {
            return Task.FromResult<IReadOnlyList<ServerProcessMetricSample>>(Array.Empty<ServerProcessMetricSample>());
        }

        return _serverProcessMetricCollector!.CollectAsync(
            request.Target.ProcessName!,
            request.ServerMetricOptions,
            cancellationToken);
    }

    private async Task RunWarmupPhaseAsync(BenchmarkScenario scenario, CancellationToken cancellationToken)
    {
        await RunPhaseAsync(
            scenario,
            scenario.WarmupDuration,
            recordTimings: false,
            cancellationToken).ConfigureAwait(false);
    }

    private Task<IReadOnlyList<RequestTiming>> RunMeasuredPhaseAsync(BenchmarkScenario scenario, CancellationToken cancellationToken)
    {
        return RunPhaseAsync(
            scenario,
            scenario.Duration,
            recordTimings: true,
            cancellationToken);
    }

    private async Task<IReadOnlyList<RequestTiming>> RunPhaseAsync(
        BenchmarkScenario scenario,
        TimeSpan duration,
        bool recordTimings,
        CancellationToken cancellationToken)
    {
        if (duration <= TimeSpan.Zero)
        {
            return Array.Empty<RequestTiming>();
        }

        using var phaseCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        phaseCancellation.CancelAfter(duration);

        var timings = new ConcurrentQueue<RequestTiming>();

        var workers = Enumerable.Range(0, scenario.Concurrency)
            .Select(_ => RunWorkerAsync(
                scenario,
                recordTimings,
                timings,
                phaseCancellation.Token))
            .ToArray();

        await Task.WhenAll(workers).ConfigureAwait(false);

        return timings.ToArray();
    }

    private async Task RunWorkerAsync(
        BenchmarkScenario scenario,
        bool recordTimings,
        ConcurrentQueue<RequestTiming> timings,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var startedAt = DateTimeOffset.UtcNow;
            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                timeoutCancellation.CancelAfter(scenario.Timeout);

                await _operationInvoker.InvokeAsync(scenario, timeoutCancellation.Token)
                    .ConfigureAwait(false);

                stopwatch.Stop();

                if (recordTimings)
                {
                    timings.Enqueue(RequestTiming.Success(startedAt, stopwatch.Elapsed));
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (OperationCanceledException ex)
            {
                stopwatch.Stop();

                if (recordTimings)
                {
                    timings.Enqueue(RequestTiming.Timeout(startedAt, stopwatch.Elapsed, ex));
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                if (recordTimings)
                {
                    timings.Enqueue(RequestTiming.Failure(startedAt, stopwatch.Elapsed, ex));
                }
            }
        }
    }

    private static BenchmarkRunResult CreateResult(
        BenchmarkRunRequest request,
        IReadOnlyList<RequestTiming> timings,
        IReadOnlyList<ServerProcessMetricSample> serverMetricSamples,
        TimeSpan actualDuration)
    {
        var successfulTimings = timings
            .Where(static timing => timing.IsSuccessful)
            .ToArray();

        return new BenchmarkRunResult
        {
            Metadata = request.Metadata,
            Scenario = request.Scenario,
            RequestTimings = timings,
            ServerMetricSamples = serverMetricSamples,
            ServerMetricSummary = MetricsAggregator.Summarize(serverMetricSamples),
            TotalRequestsAttempted = timings.Count,
            SuccessfulRequests = timings.Count(static timing => timing.IsSuccessful),
            FailedRequests = timings.Count(static timing => timing.IsFailed),
            TimedOutRequests = timings.Count(static timing => timing.IsTimedOut),
            ActualDuration = actualDuration,
            Latency = MetricsAggregator.Summarize(
                successfulTimings.Select(static timing => timing.Elapsed))
        };
    }
}