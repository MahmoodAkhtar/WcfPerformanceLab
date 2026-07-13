# Metrics and Reporting

This document defines the metrics currently captured by `WcfPerformanceLab`, how they are aggregated, and how they are rendered. It treats the Markdown report as the primary human-facing output that a developer or user reads to understand and interpret one benchmark run.

## Responsibility boundaries

The responsibilities are:

```text
WcfPerformanceLab.Benchmarking
    decides when measured collection starts and stops
    attaches timings, samples, and summaries to BenchmarkRunResult

WcfPerformanceLab.Metrics
    defines metric models
    reads the local external process
    aggregates latency and server-process samples

WcfPerformanceLab.Reporting
    renders BenchmarkRunResult as Markdown, CSV, or JSON
```

## Client-side request metrics

The measured phase records one `RequestTiming` per request attempt.

Each timing contains:

```text
request start timestamp
elapsed duration
IsSuccessful
IsFailed
IsTimedOut
exception type, when applicable
exception message, when applicable
```

The run result reports:

```text
concurrency level
total requests attempted
successful requests
failed requests
timed-out requests
actual measured duration
successful requests per second
minimum successful latency
average successful latency
p50 successful latency
p95 successful latency
p99 successful latency
maximum successful latency
```

The primary request-performance indicators are:

```text
p95 latency
p99 latency
successful requests per second
failure rate
timeout rate
```

Latency is calculated only from successful requests. Failures and timeouts are reported as separate reliability outcomes.

## Optional server-process metrics

For same-machine local testing, the benchmark can monitor the external process that hosts the target endpoint.

Collection is optional. It is enabled when:

- `BenchmarkRunRequest.ServerMetricOptions` is supplied;
- a compatible `IServerProcessMetricCollector` is supplied to `BenchmarkRunner`;
- the target has a nonblank `ProcessName`;
- exactly one matching local process is running.

The current collector samples:

```text
timestamp
process CPU percentage
private memory MB
working-set memory MB
thread count
process uptime
```

It does not currently collect:

```text
handle count
garbage-collection counts
managed heap size
allocation rate
machine-wide CPU usage
remote-host metrics
```

## Sampling interval and timing boundary

`ServerProcessMetricOptions.SamplingInterval` controls the delay between process observations and defaults to one second.

CPU usage is calculated over the elapsed interval between observations.

Memory, thread count, and uptime are point-in-time values captured at the end of each interval.

The current `BenchmarkRunner` starts process collection immediately before measured request execution and cancels it when the measured phase ends.

Therefore:

```text
warm-up request timings are excluded
warm-up process metrics are excluded
measured request timings are included
measured process metrics are included
```

The first sample is produced after the first sampling interval; there is no immediate sample at the exact start of the phase.

## Process CPU percentage

`ProcessCpuPercent` represents the monitored process's CPU use during the preceding sampling interval.

It is normalised across all logical processors:

```text
process CPU time
÷ elapsed wall time
÷ logical processor count
× 100
```

Interpretation:

```text
0%   -> no measurable CPU time used by the process
100% -> the process used the machine's full logical CPU capacity
```

For example, on an eight-logical-processor machine, one fully occupied logical processor contributes approximately 12.5%.

This value applies only to the monitored process. It is not the total CPU usage displayed for the machine.

## Memory metrics

### Private memory

`PrivateMemoryMb` is committed memory private to the monitored process.

It is useful for identifying sustained process memory growth, retention, and differences in committed private memory cost between targets.

### Working-set memory

`WorkingSetMemoryMb` is the amount of the process's memory currently resident in physical RAM.

It may contain private and shared pages. Windows can move pages into or out of the working set, so this value may fluctuate even when private committed memory remains stable.

Private memory and working set should be reported separately and should not be described as a single generic “memory usage” value.

### Unit convention

The implementation converts bytes using:

```text
1 MB = 1,024 × 1,024 bytes
```

The public property and report labels use `MB` to follow the familiar Windows-style display convention.

## Thread count

`ThreadCount` is the number of operating-system threads owned by the monitored process at the sample time.

It can help identify thread growth or unexpectedly high thread use.

It does not show whether individual threads are:

```text
active
blocked
idle
managed
native
thread-pool threads
```

## Process uptime

`ProcessUptime` is the elapsed time since the monitored process started.

It helps confirm process continuity during the run.

A reset or unexpected reduction may indicate that the target process restarted.

Uptime also provides context when compared hosts have materially different process ages.

## Server-process aggregation

When at least one sample exists, `MetricsAggregator` creates a `ServerProcessMetricSummary` containing:

```text
sample count
average CPU percentage
peak CPU percentage
average private memory MB
peak private memory MB
average working-set memory MB
peak working-set memory MB
average thread count
peak thread count
process uptime at the first sample
process uptime at the last sample
```

Samples are ordered by timestamp before first and last uptime are selected.

When no samples exist:

```text
ServerMetricSamples is empty
ServerMetricSummary is null
```

This can occur when process metrics are disabled, the measured phase is shorter than the sampling interval, or the process exits before a sample is captured.

## Report outputs

The project currently supports:

```text
Markdown summary report
CSV summary report
JSON run result
```

### Primary human-facing output

The Markdown report is the primary output intended for a developer or user to open, read, and use when understanding one benchmark run. It presents the run metadata, workload, request outcomes, successful-request latency, and optional server-process summary as clearly labelled sections and tables.

A reader should normally begin with the Markdown report because it provides the explanatory context needed to interpret the numbers, including that:

- latency values include successful requests only;
- successful requests per second excludes failed and timed-out requests;
- server-process values describe the monitored process rather than the whole machine;
- private memory and working-set memory are separate measurements;
- server-process metrics are omitted when no summary is available.

The Markdown report is a summary of the benchmark evidence. It does not contain every raw request timing or every raw server-process sample. Those collections remain available in `BenchmarkRunResult` and in the complete JSON output for deeper analysis.

### Equivalent CSV representation

The CSV report contains the same run-level information and metrics as the Markdown report. It is an equivalent structured representation intended for spreadsheet use, importing, filtering, comparison, or downstream processing. It should not be interpreted as containing additional measurements that are absent from Markdown.

The Markdown and CSV writers both consume the same `BenchmarkRunResult` and differ only in presentation. Neither summary writer currently emits the raw `RequestTimings` collection or the raw `ServerMetricSamples` collection as row-per-item exports.

## Shared summary-report content

`MarkdownReportWriter.WriteRunReport` and `CsvReportWriter.WriteRunReport` render:

```text
run overview
workload
request outcomes
successful-request latency
optional server-process metrics
```

The run overview contains target, hosting stack, target framework, binding, contract strategy, ISO 8601 start timestamp, machine name, and optional notes. Blank notes are omitted.

The workload section contains scenario name, concurrency, warm-up duration, configured measured duration, actual measured duration, and request timeout.

The request-outcome section contains attempted, successful, failed, and timed-out request counts plus successful requests per second.

The latency section explicitly states that latency includes successful requests only and contains minimum, average, p50, p95, p99, and maximum values.

The server-process section is omitted when `ServerMetricSummary` is `null`. When present, it contains sample count, average and peak CPU, average and peak private memory, average and peak working-set memory, average and peak thread count, and process uptime at the first and last samples. It also states that the values apply to the monitored process rather than the whole machine.

## Markdown summary report

`MarkdownReportWriter.WriteRunReport` produces the report a developer or user is expected to read first when reviewing a run. The report is designed to make the benchmark conditions, outcomes, latency distribution, and server-process observations understandable without inspecting the raw object model or JSON.

The Markdown writer produces a titled report with one section per metric group and two-column metric tables. The sections should be read together rather than treating any single metric as a complete conclusion:

```text
Run overview
    establishes which target and environment produced the result

Workload
    establishes the scenario and measurement conditions

Request outcomes
    shows completed work and reliability

Successful-request latency
    shows the distribution for successful requests only

Server-process metrics
    adds optional process resource context
```

For interpretation guidance beyond the definitions in this document, use `docs/metrics-interpretation-guide.md`.

Formatting is culture-invariant:

```text
latency                 2 decimal places + " ms"
durations               2 decimal places + " seconds"
CPU                      2 decimal places + "%"
memory                   2 decimal places + " MB"
throughput/averages      2 decimal places
integer counts           invariant integer text
```

Markdown table values escape vertical bars and convert line breaks to `<br>`.

## CSV summary report

The CSV writer produces one row per summary metric using this header:

```csv
section,metric,value
```

The value column contains the same display text used by the Markdown report, including units such as `workers`, `seconds`, `ms`, `%`, and `MB`. The CSV therefore favours direct human readability and equivalence with Markdown rather than separate numeric and unit columns.

The CSV includes explanatory `Note` rows for successful-request latency and server-process metrics. Values containing commas, quotes, carriage returns, or line feeds are enclosed in quotes, and embedded quotes are doubled according to standard CSV escaping rules.

## JSON output

`JsonReportWriter.WriteRunResult` serializes the complete `BenchmarkRunResult` using indented camel-case JSON.

It includes:

```text
metadata
scenario
latency summary
request counts
actual duration
requests per second
request timings
server metric samples
server metric summary
```

`serverMetricSummary` is null when no summary can be produced.

## Comparison validity

A comparison report should only compare runs that share the same:

```text
contract
payload
binding and security
fake dependency profile
machine
concurrency
measured duration
server metric enablement
sampling interval
reporting format
```

Server-process comparisons also require comparable process lifecycle conditions and exactly one matching process for each target.

Any unavoidable difference must be recorded as a benchmark limitation.

## Example comparison table

| Metric | Legacy WCF | CoreWCF | Difference |
|---|---:|---:|---:|
| Concurrency | 50 | 50 | Same |
| Requests attempted | 10,000 | 10,000 | Same |
| Successful requests/sec | 430 | 615 | +43% |
| Average latency | 28 ms | 19 ms | -32% |
| p50 latency | 22 ms | 15 ms | -32% |
| p95 latency | 71 ms | 44 ms | -38% |
| p99 latency | 115 ms | 70 ms | -39% |
| Failed requests | 0 | 0 | Same |
| Timeouts | 0 | 0 | Same |
| Average process CPU | 69% | 54% | -22% |
| Peak process CPU | 91% | 71% | -22% |
| Average private memory | 610 MB | 540 MB | -11% |
| Peak private memory | 640 MB | 565 MB | -12% |
| Average working-set memory | 525 MB | 470 MB | -10% |
| Peak working-set memory | 560 MB | 495 MB | -12% |
| Average thread count | 48 | 41 | -15% |
| Peak thread count | 55 | 47 | -15% |

## Defensible conclusion format

Use a conclusion such as:

> At 50 concurrent requests, using the same contract, client, binding, payload, service implementation, fake dependency behaviour, local machine, measured duration, and one-second sampling interval, CoreWCF achieved 43% higher successful throughput, 38% lower p95 latency, and 22% lower average normalised process CPU usage than Legacy WCF.

The conclusion should name the exact memory metric where memory is discussed. Avoid an ambiguous statement such as “used less memory.”
