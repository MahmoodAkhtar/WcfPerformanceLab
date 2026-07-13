# BenchmarkRunner explained

## Purpose

`BenchmarkRunner` is the reusable benchmark execution engine in `WcfPerformanceLab`.

It has one core responsibility:

```text
Run one benchmark operation repeatedly under a configured load profile,
optionally monitor the external target process during the measured phase,
and return a structured benchmark result.
```

It does not know whether the target is Legacy WCF or CoreWCF.

It does not create WCF bindings or channels.

It does not read process metrics directly. That work belongs to an `IServerProcessMetricCollector`.

It does not write Markdown, CSV, or JSON reports.

It runs one target at a time and returns one `BenchmarkRunResult`.

The simplest mental model is:

```text
BenchmarkRunRequest
    Target
    Scenario
    Metadata
    optional ServerProcessMetricOptions
        ↓
BenchmarkRunner
        ↓
request workload
+ optional server-process monitoring
        ↓
BenchmarkRunResult
    request timings and summary
    server samples and summary
```

## Why `BenchmarkRunner` matters

The solution compares external Legacy WCF and CoreWCF service hosts under equivalent conditions.

Both targets must therefore be exercised through the same benchmark engine:

```text
BenchmarkRunner
    -> IBenchmarkOperationInvoker
        -> same WCF client call path
            -> selected external endpoint
```

When server metrics are enabled, the same runner also controls the lifetime of process sampling so the samples correspond to the measured request phase.

## Inputs

A `BenchmarkRunRequest` contains:

```text
BenchmarkTarget
BenchmarkScenario
BenchmarkRunMetadata
optional ServerProcessMetricOptions
```

`BenchmarkTarget` identifies the endpoint and optional local process name.

`BenchmarkScenario` defines concurrency, warm-up duration, measured duration, and per-request timeout.

`BenchmarkRunMetadata` describes the target and environment.

`ServerProcessMetricOptions` enables server-process collection and defines its sampling interval. When it is `null`, no server-process metrics are collected.

## Main execution flow

The public entry point is `RunAsync`.

Its current lifecycle is:

```text
1. Validate the request and scenario.
2. Validate optional server metric configuration.
3. Run warm-up without recording official request timings or server metrics.
4. Create a cancellation boundary for metric collection.
5. Start process metric collection if requested.
6. Start the official measured stopwatch.
7. Run the measured request phase.
8. Stop the stopwatch and cancel metric collection in a finally block.
9. Await the metric collection task.
10. Aggregate request timings and server samples.
11. Return BenchmarkRunResult.
```

The important timing boundary is:

```text
Warm-up:
    request workload only

Measured phase:
    request workload
    + optional server-process sampling
```

The `finally` block ensures that metric collection is cancelled even when measured execution throws or is externally cancelled.

## Scenario validation

Before running anything, `BenchmarkRunner` checks:

```text
scenario is not null
scenario name is not blank
concurrency is greater than zero
measured duration is not negative
warm-up duration is not negative
request timeout is greater than zero
```

These checks protect the load profile from invalid values.

## Server metric validation

Server metrics are optional.

When `BenchmarkRunRequest.ServerMetricOptions` is `null`, the runner uses an empty sample list and does not require a collector or process name.

When server metrics are requested:

- an `IServerProcessMetricCollector` must have been supplied to the `BenchmarkRunner` constructor;
- `BenchmarkRunRequest.Target.ProcessName` must be nonblank.

Invalid metric configuration is rejected before warm-up begins.

This keeps configuration failures outside the official measured phase.

## Warm-up phase

Warm-up uses the same worker and invocation logic as the measured phase, but it does not record official request timings.

It allows one-time costs to settle, including:

```text
first channel creation
service activation
serializer initialization
JIT compilation
thread pool ramp-up
```

The current implementation also does not collect server-process samples during warm-up.

## Measured phase

The measured phase records one `RequestTiming` for each completed, failed, or timed-out operation attempt.

It is the only phase used for:

```text
request count
success count
failure count
timeout count
latency summary
requests per second
server-process samples
server-process summary
```

## Shared phase execution

Warm-up and measurement both use `RunPhaseAsync`.

Conceptually:

```text
Create a phase cancellation token.
Cancel it after the configured phase duration.
Create N workers, where N is scenario.Concurrency.
Let each worker invoke the operation repeatedly.
Wait for all workers to finish.
Return the recorded timings.
```

If the phase duration is zero, no workers are started.

## Concurrency model

`Concurrency` is the number of independent workers, not the total number of requests.

For example:

```text
Concurrency: 10
Measured duration: 60 seconds
```

means:

```text
Start 10 workers.
Each worker repeatedly calls the operation.
Continue until the measured phase ends.
```

The total request count is an outcome of the run. A faster service can complete more successful operations in the same duration.

## Worker loop and request outcomes

Each worker repeatedly:

```text
records the request start time
starts a stopwatch
creates a per-request timeout linked to the phase token
invokes the operation
records success, failure, or timeout during the measured phase
```

The current `RequestTiming` model uses factory methods:

```csharp
RequestTiming.Success(startedAt, elapsed)
RequestTiming.Failure(startedAt, elapsed, exception)
RequestTiming.Timeout(startedAt, elapsed, exception)
```

and exposes explicit outcome properties:

```text
IsSuccessful
IsFailed
IsTimedOut
```

Exactly one of those properties is true for each `RequestTiming` created by the factories.

## Phase cancellation versus request timeout

There are two cancellation boundaries:

```text
phase cancellation
request timeout cancellation
```

Phase cancellation ends the whole warm-up or measured phase.

Request timeout cancellation applies to one operation attempt.

The request timeout token is linked to the phase token, so an operation can be cancelled because the phase ended or because its individual timeout expired.

The runner distinguishes them:

- phase cancellation ends the worker without recording a timeout;
- an individual timeout during an active measured phase records `RequestTiming.Timeout`.

## Operation invoker

`BenchmarkRunner` depends on:

```csharp
public interface IBenchmarkOperationInvoker
{
    Task InvokeAsync(
        BenchmarkScenario scenario,
        CancellationToken cancellationToken = default);
}
```

This keeps the runner independent from WCF-specific details.

`DelegateBenchmarkOperationInvoker` adapts a delegate to this interface, which is useful when wiring a service call in a performance test or harness.

The separation is:

```text
DelegateBenchmarkOperationInvoker adapts the operation.
BenchmarkRunner executes and measures it.
```

## Server-process collector

`IServerProcessMetricCollector` represents the process-observation boundary:

```csharp
Task<IReadOnlyList<ServerProcessMetricSample>> CollectAsync(
    string processName,
    ServerProcessMetricOptions options,
    CancellationToken cancellationToken = default);
```

The current `ServerProcessMetricCollector`:

- monitors a locally running external process;
- accepts a process name with or without `.exe`;
- requires exactly one matching process;
- rejects no matches;
- rejects multiple matches rather than selecting one arbitrarily;
- samples until collection is cancelled or the process exits;
- returns samples already collected if the process exits during observation.

Cancellation is the normal mechanism used by `BenchmarkRunner` to stop collection when the measured phase finishes.

## Metrics collected

Each `ServerProcessMetricSample` contains:

```text
Timestamp
ProcessCpuPercent
PrivateMemoryMb
WorkingSetMemoryMb
ThreadCount
ProcessUptime
```

CPU is calculated over the interval preceding the sample.

Memory, thread count, and uptime are point-in-time values captured at the end of that interval.

### CPU meaning

`ProcessCpuPercent` is calculated from:

```text
process CPU time used during the interval
÷ elapsed wall time
÷ logical processor count
× 100
```

The result is normalised across the machine's logical processors.

Therefore:

```text
0%   -> no measurable process CPU use
100% -> the process consumed the machine's full logical CPU capacity
```

On an eight-logical-processor machine, one fully occupied logical processor is approximately 12.5%.

This is process CPU usage, not total machine CPU usage.

### Memory meaning

`PrivateMemoryMb` is committed memory private to the process.

`WorkingSetMemoryMb` is memory currently resident in physical RAM and can contain both private and shared pages.

The implementation uses the Windows-style convention:

```text
1 MB = 1,024 × 1,024 bytes
```

### Process uptime

`ProcessUptime` helps confirm that the same process remained alive throughout the benchmark. A reset or unexpected reduction can indicate a restart.

## Creating the result

After measured execution and process collection complete, `CreateResult`:

```text
copies metadata and scenario
stores raw RequestTimings
stores raw ServerMetricSamples
counts successful, failed, and timed-out requests
records actual measured duration
calculates latency from successful requests
aggregates server samples into ServerProcessMetricSummary
```

The request counts use:

```text
IsSuccessful
IsFailed
IsTimedOut
```

The server summary is `null` when no samples were collected.

## Latency calculation

Latency is calculated only from successful requests.

It includes:

```text
minimum
average
p50
p95
p99
maximum
```

Failures and timeouts are reported separately rather than mixed into the successful latency distribution.

## Throughput calculation

`BenchmarkRunResult.RequestsPerSecond` is:

```text
successful requests / actual measured duration
```

Failed and timed-out requests are not counted as successful throughput.

## Server metric summary

When samples exist, `MetricsAggregator` produces:

```text
sample count
average and peak CPU
average and peak private memory
average and peak working-set memory
average and peak thread count
process uptime at the first sample
process uptime at the last sample
```

Samples are ordered by timestamp before first and last uptime are selected.

## BenchmarkRunResult

`BenchmarkRunResult` is the evidence package for one target run.

It contains:

```text
what was run
which target was run
request counts and throughput
successful latency distribution
raw request timings
optional raw server-process samples
optional aggregated server-process summary
```

Reporting code can render that result as Markdown, CSV, or JSON.

## How the WCF client fits in

The WCF-specific pieces remain outside `BenchmarkRunner`:

```text
BenchmarkTarget
WcfClientOptions
WcfBindingFactory
WcfChannelInvoker<TContract>
DelegateBenchmarkOperationInvoker
BenchmarkRunner
```

The runtime chain is:

```text
BenchmarkRunner
    -> IBenchmarkOperationInvoker
        -> DelegateBenchmarkOperationInvoker
            -> WcfChannelInvoker<ICustomerService>
                -> ChannelFactory<ICustomerService>
                    -> external service endpoint
```

Process observation runs alongside that measured request workload when enabled:

```text
BenchmarkRunner
    -> IServerProcessMetricCollector
        -> external local host process
```

## Single-target execution

One `BenchmarkRunner` call measures one configured target.

For a fair comparison:

```text
Run Legacy WCF benchmark
Collect Legacy WCF result
Stop Legacy WCF host

Run CoreWCF benchmark
Collect CoreWCF result
Stop CoreWCF host

Compare equivalent results
```

The targets should not be under benchmark load simultaneously.

## Key boundaries

`BenchmarkRunner` owns:

```text
scenario validation
optional server metric configuration validation
warm-up orchestration
measured-phase orchestration
worker execution
per-request timing boundaries
request outcome classification
starting and stopping process metric collection
result creation
```

`WcfPerformanceLab.Metrics` owns:

```text
process observation
metric sample models
latency aggregation
server-process aggregation
```

`WcfPerformanceLab.WcfClient` owns:

```text
binding creation
channel creation
endpoint invocation
```

`WcfPerformanceLab.Reporting` owns:

```text
Markdown summary-report formatting
CSV summary-report formatting
complete BenchmarkRunResult JSON formatting
raw request-timing CSV formatting
raw server-process-sample CSV formatting
```

The Markdown and CSV summary formatters present the same run-level information in different formats. Raw request timings and raw server-process samples remain available through `BenchmarkRunResult`, are included in JSON, and can also be formatted as separate row-per-item CSV files by `RequestTimingsCsvFormatter` and `ServerProcessMetricSamplesCsvFormatter`.

The runner should not start or stop the external service host itself.

## Developer mental model

The most useful mental model is:

```text
BenchmarkRunner is a stopwatch-driven load loop
that can supervise measured-phase process sampling.
```

Or:

```text
Target + Scenario + Metadata + Operation
        + optional Metric Options
                    ↓
             BenchmarkRunner
                    ↓
                Warm-up
                    ↓
        Measured requests + process samples
                    ↓
             BenchmarkRunResult
```
