# Benchmark methodology

This document defines the benchmark methodology for `WcfPerformanceLab`.

The methodology must stay aligned with:

- `README.md`, which defines the purpose and comparison scope of the project;
- `docs/project-structure.md`, which defines where benchmark, metric, reporting, client, contract, unit test, and performance test responsibilities belong;
- `docs/metrics-and-reporting.md`, which defines the meaning and presentation of request and server-process metrics.

## Goal

Produce objective, repeatable evidence comparing the request/response performance of external Legacy WCF and CoreWCF service hosts under equivalent conditions.

The benchmark should support statements such as:

> Under the same contract, payload, client, service implementation behaviour, fake dependency delay, binding, machine, load profile, metric sampling configuration, and reporting format, CoreWCF achieved X% higher throughput, Y% lower p95 latency, and Z% lower average process CPU usage than Legacy WCF.

The benchmark must not assume CoreWCF is faster. Its purpose is to produce evidence.

## Primary comparison

The primary comparison is:

```text
Legacy WCF host
.NET Framework 4.6 / 4.7
System.ServiceModel server hosting

vs

CoreWCF host
.NET Framework 4.8
SDK-style project
CoreWCF NuGet packages
```

If possible, add this cleaner comparison later:

```text
Legacy WCF on .NET Framework 4.8
vs
CoreWCF on .NET Framework 4.8
```

That later comparison removes the .NET Framework version difference and gives a cleaner hosting-stack comparison.

## What is being measured

The benchmark measures the cost and behaviour of the WCF request/response pipeline exposed by external local service hosts:

```text
client
  -> System.ServiceModel client proxy
  -> endpoint transport
  -> server WCF/CoreWCF pipeline
  -> service operation
  -> response serialization
  -> client receives response
```

The main comparison is:

```text
System.ServiceModel server hosting pipeline
vs
CoreWCF server hosting pipeline
```

When local server-process collection is enabled, the benchmark also observes the operating-system process that hosts the target endpoint during the measured phase.

## What is not being measured

The benchmark should avoid measuring unstable or unrelated work, such as:

- database query performance;
- real external API latency;
- third-party network variability;
- business logic differences;
- different payloads;
- different bindings;
- different client code paths.

Where external dependencies are required, they should be replaced with deterministic fakes or stubs.

The current process collector does not measure:

- machine-wide CPU usage;
- per-thread CPU usage;
- handle count;
- .NET garbage-collection counts;
- managed heap sizes;
- allocation rates;
- metrics from a remote host.

## Core principle

The only intentional variable should be the server hosting stack.

Keep these inputs equivalent between benchmark runs:

```text
Same client
Same contract
Same DTOs
Same payload
Same binding/security
Same concrete service behaviour
Same fake dependency behaviour
Same machine
Same concurrency
Same duration
Same server metric sampling interval
Same reporting format
```

Any unavoidable difference must be explicitly recorded in the benchmark run metadata and comparison report.

## Project responsibility alignment

The methodology maps to the project structure as follows:

| Responsibility | Project |
|---|---|
| Shared service contracts and DTOs | `WcfPerformanceLab.Contracts` |
| WCF client proxy/channel creation and request execution | `WcfPerformanceLab.WcfClient` |
| Benchmark scenarios, warm-up, execution loops, load profiles, timing boundaries, and process-collection lifecycle | `WcfPerformanceLab.Benchmarking` |
| Metric models, process metric collection, latency and process summaries, and aggregation | `WcfPerformanceLab.Metrics` |
| Markdown and CSV summaries, complete JSON output, and raw request/server-process CSV formatting | `WcfPerformanceLab.Reporting` |
| Actual xUnit performance tests that intentionally run the benchmark workload | `WcfPerformanceLab.Performance.Tests` |
| Fast deterministic unit tests for production projects | The normal `*.Tests` projects |

The performance test project should call into the shared production projects. It should not duplicate benchmark orchestration, metric aggregation, client logic, or report formatting.

The measured Legacy WCF and CoreWCF hosts are external applications. They are configured benchmark targets, not projects owned by the `WcfPerformanceLab` solution.

## Execution model

Official measurements should run each endpoint separately:

```text
1. Start Legacy WCF host
2. Run Legacy WCF warm-up
3. Start request timing and optional process sampling for the Legacy WCF measured phase
4. Stop process sampling when the measured phase finishes
5. Aggregate request and process measurements
6. Produce Legacy WCF report output
7. Stop Legacy WCF host
8. Start CoreWCF host
9. Run CoreWCF warm-up
10. Start request timing and optional process sampling for the CoreWCF measured phase
11. Stop process sampling when the measured phase finishes
12. Aggregate request and process measurements
13. Produce CoreWCF report output
14. Stop CoreWCF host
15. Generate comparison report
```

Do not run both endpoints under load at the same time for official performance numbers. Running both together can introduce CPU, memory, thread pool, socket, and garbage-collection contention.

## Correctness vs performance

It is acceptable to call both services in the same test for correctness:

```text
Given same request
Call Legacy WCF
Call CoreWCF
Assert responses are equivalent
```

However, performance benchmarks should call only one target endpoint per measured run.

Correctness checks and performance measurements answer different questions and should remain separate.

## Service dependencies

Real external dependencies should be replaced with deterministic fakes where the goal is to isolate WCF/CoreWCF overhead.

Example fake dependency behaviours:

```text
0 ms delay      -> framework overhead only
10 ms delay     -> light dependency simulation
50 ms delay     -> typical dependency simulation
250 ms delay    -> slow dependency simulation
large payload   -> serialization and response-size behaviour
```

The fake dependency behaviour must be the same for both hosts in a given comparison.

## Client-side calling

The benchmark harness should use the same `System.ServiceModel` client code for both targets:

```text
Benchmark harness
  -> System.ServiceModel client proxy / ChannelFactory<T>
  -> Legacy WCF endpoint

Benchmark harness
  -> same System.ServiceModel client proxy / ChannelFactory<T>
  -> CoreWCF endpoint
```

Different client code paths should be avoided unless unavoidable. Any unavoidable difference must be documented as a benchmark limitation.

## Warm-up and measurement phases

Each official benchmark run should have a warm-up phase and a measured phase.

The warm-up phase allows one-time costs to settle, such as:

- host startup effects;
- first client channel creation;
- service activation;
- serializer initialization;
- JIT compilation;
- thread pool ramp-up.

Only the measured phase is used for official latency, throughput, request outcome, and server-process reporting.

The current implementation does not collect official request timings or server-process samples during warm-up.

## Request metrics to capture

Each measured run should capture at least:

- target host name;
- target framework and hosting stack;
- binding and security mode;
- scenario name;
- payload size or payload category;
- fake dependency delay profile;
- concurrency level;
- warm-up duration;
- measured duration;
- total requests attempted;
- successful requests;
- failed requests;
- timed-out requests;
- successful requests per second;
- latency summary including minimum, average, p50, p95, p99, and maximum;
- run timestamp;
- machine/environment notes needed to interpret the result.

These data points belong in structured models and run metadata, not only in prose.

## Optional local server-process metrics

When `ServerProcessMetricOptions` are supplied and the benchmark target identifies a local process, the measured phase may also capture:

- sample timestamp;
- process CPU percentage;
- private memory in MB;
- working-set memory in MB;
- thread count;
- process uptime.

The current process CPU value is normalised across all logical processors. A value of 100% means the process consumed the machine's full logical CPU capacity during the sampling interval. On a machine with eight logical processors, one fully occupied logical processor represents approximately 12.5%.

Private memory and working-set memory are different measurements and must not be treated as interchangeable:

- private memory represents committed memory private to the process;
- working set represents pages currently resident in physical memory and may contain private and shared pages.

The memory values use the Windows-style convention used by the implementation:

```text
1 MB = 1,024 × 1,024 bytes
```

Process uptime helps confirm that the same process remained alive throughout the measurement. A lower or reset uptime can indicate a restart.

## Server-process comparison conditions

Server-process comparisons should use:

- the same physical machine;
- the same logical processor configuration;
- the same power mode;
- the same sampling interval;
- equivalent target-host lifecycle conditions;
- exactly one matching process for each configured process name;
- the same measured-phase boundaries;
- no simultaneous benchmark load on the other target.

Materially different process ages can affect JIT state, caches, allocation behaviour, and memory residency. Process uptime should therefore be reviewed and any significant difference disclosed.

Server metrics should be enabled for both compared runs or disabled for both. A report should not imply a direct process-metric comparison where only one target was sampled.

## Reporting

Reports should make clear which values are measured, derived, or metadata.

The current formatters and performance-test file writer support:

- a Markdown summary report for one benchmark run;
- an equivalent CSV summary report for the same run;
- a complete JSON representation of `BenchmarkRunResult`, including raw request timings and raw server-process samples;
- a request-timings CSV with one row per measured request attempt;
- a server-process-metric-samples CSV with one row per collected process sample;
- separate result files for the Legacy WCF and CoreWCF targets.

`BenchmarkFileWriter` writes only the outputs selected through `BenchmarkFilesOptions`. Markdown is enabled by default; CSV summary, JSON, request timings, and server-process samples are opt-in. A cross-run comparison report remains a planned capability rather than a current formatter.

A comparison report should only compare runs that share the same contract, payload, binding/security, fake dependency profile, machine, concurrency, duration, sampling interval, and reporting format.

## Unit tests and performance tests

Normal unit tests should remain fast and deterministic. They should test their matching production projects and should not run the real performance workload.

`WcfPerformanceLab.Performance.Tests` holds the actual performance tests. These tests may take longer, require local hosts, use controlled warm-up and measurement phases, collect local process metrics, and produce benchmark result files.

Performance tests should be run intentionally when benchmark evidence is needed, not as part of every normal unit test cycle.

## Methodology checklist

Before treating a result as official benchmark evidence, confirm:

- the same contract assembly was used by both hosts;
- the same DTO and payload shape was used;
- the same client code path was used;
- the same binding and security settings were used;
- the same concrete service behaviour was used;
- the same deterministic fake dependency behaviour was used;
- the same machine was used;
- the same concurrency and duration were used;
- each endpoint was measured separately;
- warm-up was excluded from official measurements;
- failures and timeouts were counted and reported;
- run metadata was captured;
- server metrics were enabled for both runs or disabled for both;
- the same process sampling interval was used;
- each process name resolved to exactly one process;
- server-process samples cover only the measured phase;
- process CPU is interpreted as normalised whole-machine logical CPU capacity;
- private memory and working set are reported separately;
- process uptime shows no unexpected restart;
- materially different process ages are disclosed;
- the comparison report states any unavoidable differences or limitations.
