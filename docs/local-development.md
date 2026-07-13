# Local Development Notes

## Development environment

Current intended environment:

```text
Windows development laptop
Visual Studio 2022
.NET 8 SDK
xUnit
external local Legacy WCF host
external local CoreWCF host
```

These are local development examples. Official benchmark runs must still follow `docs/benchmark-methodology.md`, especially the rule that only one target endpoint is measured under load at a time.

The Legacy WCF and CoreWCF hosts are external applications. Start and stop them outside the benchmark harness, or configure a later automation layer to do so.

The harness treats each host as a configured target identified by:

```text
display name
endpoint URL
binding
optional local process name
```

## Local execution model

```text
1. Start the selected service host locally.
2. Verify that only one process with the configured process name is running.
3. Run warm-up against that target.
4. Run the measured phase with request timing and optional process sampling.
5. Stop the target service host.
6. Repeat for the other target under equivalent conditions.
7. Generate the comparison report.
```

## Local process metrics

Same-machine process monitoring is the current server metric approach.

The target should identify its process:

```json
{
  "targets": [
    {
      "name": "Legacy WCF",
      "endpointUrl": "http://localhost:8081/CustomerService",
      "processName": "LegacyWcfHost",
      "binding": "basicHttpBinding"
    },
    {
      "name": "CoreWCF",
      "endpointUrl": "http://localhost:8082/CustomerService",
      "processName": "CoreWcfHost",
      "binding": "basicHttpBinding"
    }
  ]
}
```

The process name may be configured with or without `.exe`. The collector removes the executable extension before lookup.

The current collector requires exactly one matching process:

- no matching process causes the run to fail before measurement;
- multiple matching processes cause the run to fail rather than selecting one arbitrarily;
- stop additional instances before running the benchmark.

## Enabling metric collection

Metric collection is enabled by supplying both:

- an `IServerProcessMetricCollector` to `BenchmarkRunner`;
- `ServerProcessMetricOptions` on `BenchmarkRunRequest`.

Current C# configuration:

```csharp
var metricOptions = new ServerProcessMetricOptions
{
    SamplingInterval = TimeSpan.FromSeconds(1)
};
```

When `ServerMetricOptions` is `null`, process metrics are not collected.

The current implementation does not define a repository-wide JSON binding shape for `ServerProcessMetricOptions`. A JSON configuration example should only be treated as definitive after the harness configuration layer implements it.

## Timing boundary

The current runner uses these boundaries:

```text
Warm-up:
    request workload only
    no official request timings
    no server-process samples

Measured phase:
    request workload
    official request timings
    optional server-process samples
```

Collection starts immediately before measured request execution and is cancelled when the measured phase finishes.

The first process sample is captured after the first sampling interval. A measured phase shorter than that interval may therefore produce no samples.

## Metrics observed

The local process collector currently observes:

```text
normalised process CPU percentage
private memory
working-set memory
thread count
process uptime
```

It does not collect garbage-collection counts, managed heap sizes, handle counts, or remote-host metrics.

## Initial scenario configuration example

```json
{
  "scenarios": [
    {
      "name": "GetCustomer_10Concurrency",
      "concurrency": 10,
      "durationSeconds": 60,
      "warmupSeconds": 10,
      "timeoutMilliseconds": 5000
    },
    {
      "name": "GetCustomer_50Concurrency",
      "concurrency": 50,
      "durationSeconds": 120,
      "warmupSeconds": 15,
      "timeoutMilliseconds": 5000
    }
  ]
}
```

## Local comparison guidance

For more repeatable local evidence:

- close unrelated CPU-intensive applications;
- use the same Windows power mode;
- keep the logical processor configuration unchanged;
- use the same process sampling interval for both targets;
- avoid running both target hosts under benchmark load simultaneously;
- start both hosts under reasonably comparable lifecycle conditions;
- review first and last process uptime values;
- disclose materially different process ages;
- verify that the configured process is the process hosting the endpoint;
- retain the same payload, binding, client options, concurrency, duration, and timeout.

Process CPU is normalised across all logical processors. Private memory and working set are different measurements and should be compared separately.

## Benchmark result files

The performance-test harness uses `BenchmarkFileWriter` to write selected outputs after a completed run. Markdown is written by default. CSV summary, complete JSON, raw request timings, and raw server-process samples are enabled through `BenchmarkFilesOptions`.

Generated names use the test method and UTC run timestamp:

```text
<TestMethod>_<yyyyMMddTHHmmssZ>.md
<TestMethod>_<yyyyMMddTHHmmssZ>.csv
<TestMethod>_<yyyyMMddTHHmmssZ>.json
<TestMethod>_<yyyyMMddTHHmmssZ>_RequestTimings.csv
<TestMethod>_<yyyyMMddTHHmmssZ>_ServerProcessMetricSamples.csv
```

Keep generated benchmark evidence outside source-controlled documentation unless an example is intentionally maintained.
