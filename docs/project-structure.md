# Project structure

This document describes the intended solution and folder structure for `WcfPerformanceLab`.

`WcfPerformanceLab` is a local Windows development project for comparing the request/response performance of external Legacy WCF and CoreWCF service hosts. The goal is to produce objective, repeatable benchmark evidence using the same contract, client, payload, implementation behaviour, load profile, metric configuration, and reporting format.

## Solution name

```text
WcfPerformanceLab
```

The solution file should live at the repository root:

```text
WcfPerformanceLab.slnx
```

## Recommended folder layout

```text
WcfPerformanceLab.slnx
README.md

docs/
    project-structure.md
    benchmark-methodology.md
    benchmarkrunner-explanation.md
    contract-strategy.md
    metrics-and-reporting.md
    metrics-interpretation-guide.md
    local-development.md

src/
    WcfPerformanceLab.Contracts/
    WcfPerformanceLab.WcfClient/
    WcfPerformanceLab.Benchmarking/
    WcfPerformanceLab.Metrics/
    WcfPerformanceLab.Reporting/

tests/
    WcfPerformanceLab.Contracts.Tests/
    WcfPerformanceLab.WcfClient.Tests/
    WcfPerformanceLab.Benchmarking.Tests/
    WcfPerformanceLab.Metrics.Tests/
    WcfPerformanceLab.Reporting.Tests/
    WcfPerformanceLab.Performance.Tests/
```

## External measured hosts

The Legacy WCF and CoreWCF service hosts being measured are external applications. They are not part of the `WcfPerformanceLab` solution.

`WcfPerformanceLab` owns the shared benchmark contracts, WCF client caller, benchmark orchestration, metrics, reporting, and test harness. It does not own the measured host implementations.

The external hosts must expose equivalent endpoints using the same contract, DTOs, payload shape, binding/security configuration, and service behaviour expected by the benchmark scenario.

## Project responsibilities

### `src/WcfPerformanceLab.Contracts`

Contains shared service contracts, request/response DTOs, and contract-level types used consistently by both measured hosts and the benchmark client.

It should avoid implementation-specific dependencies.

### `src/WcfPerformanceLab.WcfClient`

Contains WCF client-side endpoint and channel code.

Current responsibilities include:

```text
BenchmarkTarget
WcfClientOptions
WcfBindingFactory
NetTcpBindingFactory
WcfChannelInvoker<TContract>
```

`BenchmarkTarget` includes the optional local process name used when server-process monitoring is enabled.

The benchmark should avoid different client code paths for Legacy WCF and CoreWCF unless unavoidable and explicitly documented.

### `src/WcfPerformanceLab.Benchmarking`

Contains benchmark orchestration.

Current responsibilities include:

```text
BenchmarkScenario
BenchmarkRunRequest
BenchmarkRunMetadata
BenchmarkRunResult
IBenchmarkOperationInvoker
DelegateBenchmarkOperationInvoker
BenchmarkRunner
```

`BenchmarkRunner`:

- validates the scenario;
- validates optional process metric configuration;
- runs warm-up;
- runs the measured request workload;
- starts and stops process collection around the measured phase;
- classifies request outcomes;
- attaches raw timings, raw process samples, and aggregated summaries to `BenchmarkRunResult`.

It should not read operating-system process data directly, create WCF bindings, or format reports.

### `src/WcfPerformanceLab.Metrics`

Contains metric models, process collection, and aggregation.

Current responsibilities include:

```text
RequestTiming
LatencySummary
ServerProcessMetricOptions
ServerProcessMetricSample
ServerProcessMetricSummary
IServerProcessMetricCollector
ServerProcessMetricCollector
MetricsAggregator
```

The project owns:

- per-request outcome and duration models;
- latency aggregation;
- local external-process observation;
- process sample models;
- process summary aggregation.

It does not decide when a benchmark phase starts or how a report is presented.

### `src/WcfPerformanceLab.Reporting`

Contains reporting logic.

Current responsibilities include:

```text
MarkdownReportFormatter
CsvReportFormatter
JsonResultFormatter
RequestTimingsCsvFormatter
ServerProcessMetricSamplesCsvFormatter
```

It renders `BenchmarkRunResult` as:

```text
human-readable Markdown summary report
equivalent CSV summary report
structured JSON containing the complete result
```

The summary CSV formatter does not mix row-level observations into the summary. `RequestTimingsCsvFormatter` and `ServerProcessMetricSamplesCsvFormatter` provide separate row-per-request and row-per-server-sample exports. Raw timings and samples are also retained by `BenchmarkRunResult` and serialized by `JsonResultFormatter`.

It must not run the benchmark or read the target process.

Because the current report writers accept `BenchmarkRunResult`, `WcfPerformanceLab.Reporting` references `WcfPerformanceLab.Benchmarking` as well as metric types exposed through the result.

## Test project responsibilities

### Normal unit test projects

The following are normal xUnit projects:

```text
tests/WcfPerformanceLab.Contracts.Tests
tests/WcfPerformanceLab.WcfClient.Tests
tests/WcfPerformanceLab.Benchmarking.Tests
tests/WcfPerformanceLab.Metrics.Tests
tests/WcfPerformanceLab.Reporting.Tests
```

Examples:

| Test project | Tests |
|---|---|
| `WcfPerformanceLab.Contracts.Tests` | Contract names, namespaces, DTO member ordering, and wire-compatibility conventions |
| `WcfPerformanceLab.WcfClient.Tests` | Binding creation, endpoint configuration, client options, and unsupported binding behaviour |
| `WcfPerformanceLab.Benchmarking.Tests` | Scenario validation, warm-up handling, request outcome classification, process metric orchestration, and required metric configuration |
| `WcfPerformanceLab.Metrics.Tests` | Latency aggregation, empty-sample behaviour, server sample aggregation, process selection, and collector argument validation |
| `WcfPerformanceLab.Reporting.Tests` | Markdown and CSV summary formatting, JSON serialization, raw request/server-process CSV formatting, ordering, escaping, optional-section omission, and null validation |

These tests should be fast and deterministic. They should not run the real performance workload.

### `tests/WcfPerformanceLab.Performance.Tests`

This xUnit project holds the actual performance tests.

They may:

- take longer;
- require local Legacy WCF or CoreWCF hosts;
- use controlled warm-up and measured phases;
- collect local server-process metrics;
- produce benchmark result files;
- run intentionally rather than in every normal unit-test cycle.

The performance tests should call shared production projects instead of duplicating orchestration, collection, aggregation, or reporting logic.

## Target frameworks

| Project | Target framework |
|---|---|
| `WcfPerformanceLab.Contracts` | `netstandard2.0` |
| `WcfPerformanceLab.WcfClient` | `net8.0` |
| `WcfPerformanceLab.Benchmarking` | `net8.0` |
| `WcfPerformanceLab.Metrics` | `net8.0` |
| `WcfPerformanceLab.Reporting` | `net8.0` |
| `WcfPerformanceLab.Contracts.Tests` | `net8.0` |
| `WcfPerformanceLab.WcfClient.Tests` | `net8.0` |
| `WcfPerformanceLab.Benchmarking.Tests` | `net8.0` |
| `WcfPerformanceLab.Metrics.Tests` | `net8.0` |
| `WcfPerformanceLab.Reporting.Tests` | `net8.0` |
| `WcfPerformanceLab.Performance.Tests` | `net8.0` |

## Why `WcfPerformanceLab.Contracts` targets `netstandard2.0`

This allows shared contracts and DTOs to be referenced from modern .NET projects and .NET Framework-based WCF host projects.

## Why the other projects target `net8.0`

The client, benchmarking, metrics, reporting, and test projects use a modern .NET tooling and test stack for local Windows development.

## Dependency guidance

The current dependency direction is:

```text
Contracts
    <- WcfClient
        <- Benchmarking
            <- Reporting
            <- Performance.Tests

Metrics
    <- Benchmarking
        <- Reporting
        <- Performance.Tests
```

More explicitly:

- `Contracts` should not reference other `WcfPerformanceLab` projects.
- `WcfClient` may reference `Contracts`.
- `Benchmarking` may reference `WcfClient` and `Metrics`.
- `Reporting` references `Benchmarking` because its formatters accept `BenchmarkRunResult`; it may also use `Metrics` types.
- Normal unit test projects should primarily reference the project they test.
- `Performance.Tests` may reference contracts, client, benchmarking, metrics, and reporting.

## Separation between unit tests and performance tests

Normal unit tests answer questions such as:

```text
Does this class behave correctly?
Does aggregation produce the expected summary?
Does process metric validation reject invalid configuration?
Does a report formatter produce the expected output?
```

Performance tests answer questions such as:

```text
How does the Legacy WCF request/response path perform?
How does the CoreWCF path perform under the same load?
What are the latency, throughput, reliability, CPU, memory, and thread profiles?
```

This separation keeps the normal suite fast while allowing performance evidence to be produced deliberately.

## Notes

The benchmark should avoid measuring unstable external work such as database latency, real external API latency, third-party network variability, different business logic, different payloads, or different client paths.

Where dependencies are needed, use deterministic fakes or stubs.

The current server-process collector is a same-machine observer. It does not collect remote-host metrics or runtime-specific metrics such as garbage-collection counts.
