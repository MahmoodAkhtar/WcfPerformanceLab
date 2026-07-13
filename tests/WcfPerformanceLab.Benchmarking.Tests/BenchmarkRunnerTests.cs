using WcfPerformanceLab.Benchmarking;
using WcfPerformanceLab.Metrics;
using WcfPerformanceLab.WcfClient;

namespace WcfPerformanceLab.Benchmarking.Tests;

public sealed class BenchmarkRunnerTests
{
    [Fact]
    public async Task RunAsync_records_only_the_measured_phase_in_result_timings()
    {
        var invocationCount = 0;
        var runner = new BenchmarkRunner(new DelegateBenchmarkOperationInvoker((_, _) =>
        {
            Interlocked.Increment(ref invocationCount);
            return Task.CompletedTask;
        }));

        var result = await runner.RunAsync(CreateRequest(CreateScenario(
            warmupDuration: TimeSpan.FromMilliseconds(20),
            duration: TimeSpan.FromMilliseconds(20))));

        Assert.True(result.TotalRequestsAttempted > 0);
        Assert.True(invocationCount > result.TotalRequestsAttempted);
        Assert.Equal(result.TotalRequestsAttempted, result.SuccessfulRequests);
        Assert.Equal(0, result.FailedRequests);
        Assert.Equal(0, result.TimedOutRequests);
        Assert.NotSame(LatencySummary.Empty, result.Latency);
        Assert.All(result.RequestTimings, timing => Assert.True(timing.IsSuccessful));
    }

    [Fact]
    public async Task RunAsync_classifies_operation_exceptions_as_failed_requests()
    {
        var runner = new BenchmarkRunner(new DelegateBenchmarkOperationInvoker((_, _) =>
            throw new InvalidOperationException("service rejected request")));

        var result = await runner.RunAsync(CreateRequest(CreateScenario(
            duration: TimeSpan.FromMilliseconds(20))));

        Assert.True(result.TotalRequestsAttempted > 0);
        Assert.Equal(result.TotalRequestsAttempted, result.FailedRequests);
        Assert.Equal(0, result.SuccessfulRequests);
        Assert.Equal(0, result.TimedOutRequests);
        Assert.Same(LatencySummary.Empty, result.Latency);
        Assert.All(result.RequestTimings, timing =>
        {
            Assert.True(timing.IsFailed);
            Assert.Equal(nameof(InvalidOperationException), timing.ErrorType);
            Assert.Equal("service rejected request", timing.ErrorMessage);
        });
    }

    [Fact]
    public async Task RunAsync_classifies_per_request_cancellation_as_timeout()
    {
        var runner = new BenchmarkRunner(new DelegateBenchmarkOperationInvoker((_, cancellationToken) =>
            Task.Delay(TimeSpan.FromSeconds(5), cancellationToken)));

        var result = await runner.RunAsync(CreateRequest(CreateScenario(
            duration: TimeSpan.FromMilliseconds(30),
            timeout: TimeSpan.FromMilliseconds(1))));

        Assert.True(result.TotalRequestsAttempted > 0);
        Assert.Equal(result.TotalRequestsAttempted, result.TimedOutRequests);
        Assert.Equal(0, result.SuccessfulRequests);
        Assert.Equal(0, result.FailedRequests);
        Assert.Same(LatencySummary.Empty, result.Latency);
        Assert.All(result.RequestTimings, timing => Assert.True(timing.IsTimedOut));
    }

    [Fact]
    public async Task RunAsync_starts_server_metric_collection_and_summarizes_returned_samples()
    {
        var options = new ServerProcessMetricOptions { SamplingInterval = TimeSpan.FromMilliseconds(1) };
        var samples = new[]
        {
            Sample("2026-07-12T10:00:00Z", cpu: 10, privateMemory: 64, workingSet: 96, threads: 8, uptime: TimeSpan.FromMinutes(2)),
            Sample("2026-07-12T10:00:01Z", cpu: 30, privateMemory: 80, workingSet: 120, threads: 10, uptime: TimeSpan.FromMinutes(2).Add(TimeSpan.FromSeconds(1)))
        };
        var collector = new RecordingMetricCollector(samples);
        var runner = new BenchmarkRunner(
            new DelegateBenchmarkOperationInvoker((_, _) => Task.CompletedTask),
            collector);

        var result = await runner.RunAsync(CreateRequest(
            CreateScenario(duration: TimeSpan.FromMilliseconds(10)),
            serverMetricOptions: options));

        Assert.Equal("LegacyWcfHost", collector.ProcessName);
        Assert.Same(options, collector.Options);
        Assert.Same(samples, result.ServerMetricSamples);
        Assert.NotNull(result.ServerMetricSummary);
        Assert.Equal(2, result.ServerMetricSummary.SampleCount);
        Assert.Equal(20, result.ServerMetricSummary.AverageCpuPercent);
        Assert.Equal(80, result.ServerMetricSummary.PeakPrivateMemoryMb);
    }

    [Fact]
    public async Task RunAsync_rejects_invalid_requests_before_invoking_operations()
    {
        var invocationCount = 0;
        var runner = new BenchmarkRunner(new DelegateBenchmarkOperationInvoker((_, _) =>
        {
            invocationCount++;
            return Task.CompletedTask;
        }));

        await Assert.ThrowsAsync<ArgumentNullException>(() => runner.RunAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => runner.RunAsync(CreateRequest(CreateScenario(name: " "))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => runner.RunAsync(CreateRequest(CreateScenario(concurrency: 0))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => runner.RunAsync(CreateRequest(CreateScenario(duration: TimeSpan.FromMilliseconds(-1)))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => runner.RunAsync(CreateRequest(CreateScenario(warmupDuration: TimeSpan.FromMilliseconds(-1)))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => runner.RunAsync(CreateRequest(CreateScenario(timeout: TimeSpan.Zero))));

        Assert.Equal(0, invocationCount);
    }

    [Fact]
    public async Task RunAsync_requires_a_metric_collector_and_process_name_when_metric_options_are_supplied()
    {
        var request = CreateRequest(serverMetricOptions: new ServerProcessMetricOptions());
        var runnerWithoutCollector = new BenchmarkRunner(
            new DelegateBenchmarkOperationInvoker((_, _) => Task.CompletedTask));

        var missingCollector = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runnerWithoutCollector.RunAsync(request));

        Assert.Contains(nameof(IServerProcessMetricCollector), missingCollector.Message);

        var runnerWithCollector = new BenchmarkRunner(
            new DelegateBenchmarkOperationInvoker((_, _) => Task.CompletedTask),
            new RecordingMetricCollector(Array.Empty<ServerProcessMetricSample>()));

        var missingProcessName = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runnerWithCollector.RunAsync(CreateRequest(
                target: CreateTarget(processName: " "),
                serverMetricOptions: new ServerProcessMetricOptions())));

        Assert.Contains("process name", missingProcessName.Message);
    }

    [Fact]
    public async Task Delegate_invoker_forwards_scenario_and_cancellation_token()
    {
        var scenario = CreateScenario();
        using var cancellation = new CancellationTokenSource();
        BenchmarkScenario? observedScenario = null;
        CancellationToken observedCancellationToken = default;

        var invoker = new DelegateBenchmarkOperationInvoker((currentScenario, cancellationToken) =>
        {
            observedScenario = currentScenario;
            observedCancellationToken = cancellationToken;
            return Task.CompletedTask;
        });

        await invoker.InvokeAsync(scenario, cancellation.Token);

        Assert.Same(scenario, observedScenario);
        Assert.Equal(cancellation.Token, observedCancellationToken);
        Assert.Throws<ArgumentNullException>(() => new DelegateBenchmarkOperationInvoker(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => invoker.InvokeAsync(null!));
    }

    private static BenchmarkRunRequest CreateRequest(
        BenchmarkScenario? scenario = null,
        BenchmarkTarget? target = null,
        ServerProcessMetricOptions? serverMetricOptions = null)
    {
        return new BenchmarkRunRequest(
            target ?? CreateTarget(),
            scenario ?? CreateScenario(),
            new BenchmarkRunMetadata
            {
                TargetName = "Legacy WCF",
                HostingStack = "System.ServiceModel",
                TargetFramework = "net48",
                Binding = "basicHttpBinding",
                ContractStrategy = "shared contract assembly",
                StartedAt = new DateTimeOffset(2026, 7, 12, 10, 0, 0, TimeSpan.Zero),
                MachineName = "build-agent"
            },
            serverMetricOptions);
    }

    private static BenchmarkScenario CreateScenario(
        string name = "GetCustomer",
        int concurrency = 1,
        TimeSpan? duration = null,
        TimeSpan? warmupDuration = null,
        TimeSpan? timeout = null)
    {
        return new BenchmarkScenario
        {
            Name = name,
            Concurrency = concurrency,
            Duration = duration ?? TimeSpan.Zero,
            WarmupDuration = warmupDuration ?? TimeSpan.Zero,
            Timeout = timeout ?? TimeSpan.FromSeconds(1)
        };
    }

    private static BenchmarkTarget CreateTarget(string? processName = "LegacyWcfHost")
    {
        return new BenchmarkTarget
        {
            Name = "Legacy WCF",
            EndpointUrl = new Uri("http://localhost:8081/CustomerService"),
            Binding = "basicHttpBinding",
            ProcessName = processName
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

    private sealed class RecordingMetricCollector : IServerProcessMetricCollector
    {
        private readonly IReadOnlyList<ServerProcessMetricSample> _samples;

        public RecordingMetricCollector(IReadOnlyList<ServerProcessMetricSample> samples)
        {
            _samples = samples;
        }

        public string? ProcessName { get; private set; }
        public ServerProcessMetricOptions? Options { get; private set; }

        public Task<IReadOnlyList<ServerProcessMetricSample>> CollectAsync(
            string processName,
            ServerProcessMetricOptions options,
            CancellationToken cancellationToken = default)
        {
            ProcessName = processName;
            Options = options;

            return Task.FromResult(_samples);
        }
    }
}
