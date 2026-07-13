# Metrics interpretation guide

This guide explains how to interpret the request and server-process metrics produced by `WcfPerformanceLab`.

It complements `docs/metrics-and-reporting.md`:

```text
metrics-and-reporting.md
    What is collected?
    How is it calculated?
    How is it exported?

metrics-interpretation-guide.md
    What might the values indicate?
    What should not be concluded?
    Which combinations deserve investigation?
```

## Core interpretation principles

Metrics provide evidence, not an automatic diagnosis.

A value such as `70% CPU`, `600 MB private memory`, or `80 ms p95 latency` has limited meaning without the workload and comparison context.

Use these principles:

1. Compare equivalent runs rather than isolated numbers.
2. Look at trends and combinations of metrics.
3. Distinguish correlation from cause.
4. Prefer repeated runs over a single run.
5. Treat averages, percentiles, and peaks differently.
6. Consider payload, concurrency, timeout, process age, sampling interval, machine state, and host configuration.
7. Do not assume a lower number is always better.
8. Do not treat one metric as proof of a specific implementation defect.

Prefer wording such as:

```text
may indicate
is consistent with
suggests
requires further investigation
```

Avoid wording such as:

```text
proves
definitely means
must be caused by
```

## Request metrics

The request metrics describe how much work completed, how long successful work took, and how often requests failed or timed out.

The main values are:

```text
requests attempted
successful requests
failed requests
timed-out requests
successful requests per second
minimum latency
average latency
p50 latency
p95 latency
p99 latency
maximum latency
```

## Requests attempted

`TotalRequestsAttempted` includes successful, failed, and timed-out requests:

```text
requests attempted
=
successful requests
+ failed requests
+ timed-out requests
```

A higher attempted-request count is not automatically better. It must be interpreted with success rate, timeout rate, throughput, and latency.

## Successful requests

Successful requests are the operations that completed without being classified as failed or timed out.

They are used to calculate successful throughput and latency.

A run with more successful requests is still not necessarily better if it requires materially more CPU, memory, or threads, or if tail latency becomes unacceptable.

## Failed requests

A failed request completed with an exception other than the configured timeout classification.

Failures may indicate:

```text
service exceptions
serialization failures
connection failures
channel faults
invalid requests
host instability
resource exhaustion
implementation defects
```

The count alone does not identify the cause. Use `ErrorType` and `ErrorMessage` in the raw request timings.

A comparison with materially different failure counts is not a clean performance comparison.

## Timed-out requests

A timeout means the request did not complete within the configured per-request timeout.

A timeout is not the same as a slow successful request.

Timeouts may indicate:

```text
service saturation
blocked work
slow dependencies
lock contention
connection limits
thread starvation
insufficient timeout configuration
host instability
```

Both compared runs should use the same timeout.

Higher throughput accompanied by more timeouts may not represent better usable performance.

## Successful requests per second

`RequestsPerSecond` is:

```text
successful requests
÷ actual measured duration
```

Higher throughput is desirable only when the following are also comparable:

```text
failure rate
timeout rate
payload
binding
concurrency
latency
server behaviour
machine conditions
```

Useful patterns:

| Pattern | Possible interpretation |
|---|---|
| Higher throughput, similar latency and reliability | Better request-processing capacity |
| Higher throughput, lower latency, similar or lower CPU | Strong evidence of improved efficiency |
| Higher throughput, much higher CPU | More work completed at greater CPU cost |
| Higher throughput, more failures or timeouts | Potentially misleading result |

### Misconception

> Higher throughput always means better performance.

This is false when reliability worsens, tail latency becomes unacceptable, or resource cost becomes disproportionate.

## Average latency

Average latency is the arithmetic mean duration of successful requests.

It can hide a slow tail.

Example:

```text
Most requests: 10 ms
A small number: 1,000 ms
```

The average may still look acceptable while some users experience severe delays.

Always read average latency with p50, p95, p99, and maximum latency.

## p50 latency

p50 is the median successful-request latency:

```text
50% of successful requests completed in this time or less
50% took longer
```

It is useful for describing the middle or typical successful request.

It does not describe tail behaviour.

## p95 latency

p95 means:

```text
95% of successful requests completed in this time or less
5% took longer
```

It is useful because it exposes a meaningful slow tail.

Example:

```text
p50: 20 ms
p95: 150 ms
```

This suggests most requests are fast but a minority are much slower.

Possible causes include:

```text
contention
periodic pauses
connection behaviour
thread scheduling
cache misses
runtime pauses
host resource pressure
```

The percentile alone does not identify the cause.

## p99 latency

p99 means:

```text
99% of successful requests completed in this time or less
1% took longer
```

It exposes more extreme tail behaviour than p95.

### Sample-size caution

Percentiles become less stable with small request counts.

A p99 based on only 50 successful requests is weak evidence because one observation can dominate it.

Confirm that a run produced enough successful requests before drawing conclusions from p99.

## Maximum latency

Maximum latency is the slowest successful request observed.

It can reveal outliers but should not normally be used alone.

One unusually slow request may result from:

```text
operating-system scheduling
background machine activity
runtime pauses
first-use behaviour
temporary contention
```

A repeated pattern is more meaningful than one isolated maximum.

## Reading latency values together

| Pattern | Possible interpretation |
|---|---|
| p50, p95, and p99 all improve | Broad latency improvement |
| p50 stable, p95 and p99 worsen | Tail-latency problem |
| p50 improves, p99 worsens | Typical requests improved but outliers worsened |
| Average stable, p99 rises | Average is hiding tail degradation |
| Maximum rises, percentiles stable | Possibly one isolated outlier |
| All percentiles rise with concurrency | The target may be approaching saturation |

## Process CPU percentage

`ProcessCpuPercent` represents the monitored process's CPU use during the preceding sampling interval.

It is normalised across all logical processors:

```text
0%
    no measurable CPU time used by the process

100%
    the process used the machine's full logical CPU capacity
```

On an eight-logical-processor machine:

```text
one fully occupied logical processor
≈ 12.5% normalised process CPU
```

This describes the monitored process, not total machine CPU usage.

## High CPU is not automatically bad

A benchmark is intended to make the server do work.

Higher CPU may mean the process is:

```text
processing more requests
completing work faster
using available capacity effectively
trading CPU for lower latency
```

The better questions are:

```text
How much successful work completed?
What latency was achieved?
How many failures or timeouts occurred?
How does CPU compare under equivalent load?
```

## CPU interpretation patterns

| Pattern | Possible interpretation |
|---|---|
| High CPU, high throughput, acceptable latency | Available CPU may be used effectively |
| High CPU, low throughput | CPU-expensive work, contention, serialization cost, retries, or allocation overhead |
| CPU near its ceiling, latency rising | Possible CPU saturation |
| Low CPU, high latency | Blocking, I/O wait, dependency delay, connection limits, or waiting threads |
| Lower CPU, equal throughput and latency | Possible CPU-efficiency improvement |
| Lower CPU, lower throughput | Lower CPU is not necessarily better |
| CPU spikes with p95 or p99 spikes | Short periods of contention or expensive work |
| CPU stable while latency rises | The bottleneck may not be CPU |

## Average CPU versus peak CPU

Average CPU describes typical process CPU use across samples.

Peak CPU is the highest sampled interval.

A high peak with a moderate average may be a short burst.

A high average close to the peak indicates sustained CPU pressure.

Because CPU is sampled, the true instantaneous maximum may occur between observations.

## Private memory

`PrivateMemoryMb` is committed memory private to the process.

It helps identify:

```text
retained private memory
committed process memory cost
growth over time
differences between targets
```

## Private-memory interpretation patterns

| Pattern | Possible interpretation |
|---|---|
| Rises early then stabilises | Normal initialization, caching, buffering, or serializer setup |
| Continues rising throughout a long run | Retention, cache growth, buffering, or a possible leak |
| Higher than another target but stable | Higher steady-state private-memory cost |
| Higher memory with higher throughput | Possible space-for-speed trade-off |
| Remains high after load reduces | Memory may still be committed or retained |
| Repeated runs start progressively higher | Process-state accumulation or retained data |

## High private memory does not prove a leak

A single high value does not establish a memory leak.

Stronger evidence includes:

```text
sustained growth
repeatable growth
growth under equivalent workload
failure to reach a stable plateau
growth across repeated cycles
retained objects confirmed by profiling
```

Non-leak explanations include:

```text
intentional caching
buffer pools
runtime initialization
JIT-related structures
larger payloads
memory retained for reuse
```

Use a memory profiler or dump analysis to prove retained-object behaviour.

## Working-set memory

`WorkingSetMemoryMb` is the amount of the process's memory that is currently loaded into physical RAM.

Before interpreting this metric, it helps to understand a few operating-system memory terms.

### Memory terminology

```text
Committed memory
    Memory that Windows has promised to make available to the process.

Memory page
    A small fixed-size block that Windows uses to manage memory.
    On typical Windows systems, a page is commonly 4 KB, although the
    exact size can vary.

Resident
    Currently loaded into physical RAM.

Non-resident
    Still owned or referenced by the process, but not currently loaded
    into physical RAM.

Working set
    The collection of the process's memory pages that are currently
    loaded into physical RAM.

Trimming
    Windows removing some pages from physical RAM without necessarily
    causing the process to release the committed memory.
```

A page is simply a small chunk of memory that Windows tracks as one unit.

A page is **resident** when it is currently present in physical RAM. A page can become non-resident while the process still retains or refers to that memory. Windows can load it back into RAM later when the process needs it.

When Windows **trims** a process's working set, it removes some pages from physical RAM. This does not necessarily mean the process released that memory. That is why working set can fall while private memory remains stable.

The working set may include:

```text
private memory pages
shared memory pages
application code
runtime code and data
mapped files or other mapped data
```

Working set can therefore change even when committed private memory does not.

## Working-set interpretation patterns

| Pattern | Possible interpretation |
|---|---|
| Working set rises | More of the process's memory is currently loaded into physical RAM. |
| Working set falls while private memory stays stable | The process still retains roughly the same private committed memory, but Windows may have moved some of it out of physical RAM. |
| Working set fluctuates while private memory stays stable | Windows may be moving memory into and out of physical RAM as part of normal memory management. |
| Working set rises with private memory | The process has committed more private memory, and more of its memory is currently loaded into physical RAM. |
| Working set is lower than private memory | Some private committed memory is not currently loaded into physical RAM. |
| Working set exceeds private memory | Shared memory and other resident pages may be contributing to the working set. |

## Private memory and working set are not interchangeable

```text
Private memory
    Memory committed exclusively to the process, whether or not all of
    it is currently loaded into physical RAM.

Working set
    Memory belonging to or used by the process that is currently loaded
    into physical RAM. It may include both private and shared memory.
```

| Private memory | Working set | Possible interpretation |
|---|---|---|
| Rising | Rising | The process has committed more private memory, and more of its memory is currently loaded into physical RAM. |
| Rising | Stable | The process has committed more private memory, but the amount currently loaded into physical RAM has not increased by the same amount. |
| Stable | Falling | The process still retains roughly the same private committed memory, but Windows may have moved some of its memory out of physical RAM. |
| Stable | Rising | The process has not committed much more private memory, but Windows has loaded more of its existing memory into physical RAM. |
| Stable | Stable | Memory use may have reached a steady state. |

Avoid:

```text
Target A used less memory.
```

Prefer:

```text
Target A used less average private memory.
```

or:

```text
Target A had a lower average working set.
```

## Thread count

`ThreadCount` is the number of operating-system threads owned by the process at the sample time.

It can provide evidence of:

```text
thread growth
host ramp-up
possible blocking
possible unbounded thread creation
hosting-model differences
```

It does not show whether threads are:

```text
active
blocked
idle
managed
native
thread-pool threads
```

## Thread-count interpretation patterns

| Pattern | Possible interpretation |
|---|---|
| Rises during warm-up and stabilises | Normal runtime or thread-pool ramp-up |
| Rises with concurrency then plateaus | May be expected for the hosting model |
| Continues increasing | Blocked calls, thread leakage, sync-over-async, or unbounded creation |
| High thread count, low CPU, high latency | Many threads may be waiting or blocked |
| High thread count, high CPU | Heavy parallel work or scheduling overhead |
| Lower thread count, equal throughput | Possible improvement in thread efficiency |
| Sudden thread-count drop | Thread completion or host lifecycle change |

## More threads do not automatically mean more throughput

Additional threads can improve parallelism.

Too many threads can increase:

```text
context switching
scheduler overhead
lock contention
memory overhead
cache disruption
```

Read thread count with CPU, throughput, latency, and reliability.

## Process uptime

`ProcessUptime` is the elapsed time since the monitored process started.

It provides evidence about:

```text
process continuity
process age at benchmark time
```

Example:

```text
First sample uptime: 20 seconds
Last sample uptime: 80 seconds
```

For a 60-second measured phase, this is consistent with one process remaining alive throughout measurement.

## Uptime interpretation patterns

| Pattern | Possible interpretation |
|---|---|
| Uptime increases normally | The same process likely remained alive |
| Uptime resets or becomes lower | Possible process restart or different instance |
| One target is fresh, the other long-running | Different JIT, cache, and memory states |
| Uptime span shorter than expected | The process may have exited early |

Process age does not automatically invalidate a result, but materially different ages should be disclosed.

## Combining metrics

The strongest interpretations usually come from combinations.

## Throughput, latency, and CPU

| Pattern | Possible interpretation |
|---|---|
| Throughput rises, latency falls, CPU falls | Strong indication of improved efficiency |
| Throughput rises, latency stable, CPU rises | More work completed at greater CPU cost |
| Throughput falls, latency rises, CPU near 100% | Possible CPU saturation |
| Throughput falls, latency rises, CPU low | Blocking, dependency delay, connection bottleneck, or waiting threads |
| Throughput stable, CPU lower | Possible CPU-efficiency improvement |
| CPU lower, throughput lower | Lower CPU may simply reflect less completed work |

## Latency distribution patterns

| Pattern | Possible interpretation |
|---|---|
| p50 stable, p95 rises | A minority of requests became slower |
| p50 and p95 stable, p99 rises | Extreme-tail degradation |
| Average improves, p99 worsens | Typical performance improved but worst-tail behaviour degraded |
| p50, p95, and p99 all rise | Broad slowdown |
| Maximum rises alone | Possibly an isolated outlier |

## Memory and throughput patterns

| Pattern | Possible interpretation |
|---|---|
| Throughput rises, private memory rises and stabilises | Possible cache or buffer trade-off |
| Throughput stable, private memory continues rising | Possible retention requiring investigation |
| Working set fluctuates, private memory stable | Likely residency changes |
| Private memory rises across repeated runs | Possible accumulation in a long-running process |
| Memory rises only with larger payloads | Payload-related buffering or retention |

## Thread count, CPU, and latency patterns

| Pattern | Possible interpretation |
|---|---|
| Thread count rises, CPU low, latency rises | Possible blocked or waiting threads |
| Thread count rises, CPU high, throughput rises | More parallel work may be completing |
| Thread count rises continuously, throughput stable | Possible thread inefficiency or leakage |
| Thread count falls after load ends | Threads may be retiring normally |
| High thread count with many timeouts | Possible blocked work or insufficient capacity |

## Reliability and throughput patterns

| Pattern | Possible interpretation |
|---|---|
| Throughput rises, failures remain equal | Potential capacity improvement |
| Throughput rises, failures rise | Improvement may be misleading |
| Throughput stable, timeouts fall | Reliability improvement |
| Latency improves, failures increase | Faster successes do not compensate automatically for worse reliability |
| Errors differ between targets | Investigate correctness and configuration first |

## Common misconceptions

### Lower CPU always means better performance

False.

Lower CPU may mean:

```text
less work completed
more waiting
more blocking
lower concurrency
earlier failures
```

Evaluate CPU with throughput, latency, and reliability.

### Higher throughput always means better performance

False when failures, timeouts, tail latency, or resource cost worsen.

### Average latency describes every user's experience

False.

Average can hide a slow tail. Use p50 for the middle and p95/p99 for tail behaviour.

### High working set proves a memory leak

False.

Working set is influenced by Windows memory management and includes resident private and shared pages.

### High private memory proves a memory leak

False.

A leak requires stronger evidence of sustained, repeatable, non-stabilising growth and retained objects.

### More threads mean more throughput

False.

Excessive threads can increase scheduling overhead and contention.

### One peak proves a problem

False.

A single peak may be transient. Repeated and sustained patterns are stronger evidence.

### Two runs on the same laptop are automatically comparable

False.

Comparability also depends on:

```text
payload
binding
client options
concurrency
duration
timeout
sampling interval
process age
power mode
background activity
host configuration
```

### Server metrics explain the root cause

False.

They identify patterns and direct investigation. Root-cause analysis may require logs, traces, profilers, dumps, runtime counters, or application instrumentation.

## When to investigate further

Additional investigation is appropriate when:

- p95 or p99 degrades repeatedly;
- failures or timeouts differ materially;
- CPU remains near saturation;
- private memory grows without stabilising;
- thread count rises throughout a run;
- process uptime suggests a restart;
- throughput falls while CPU remains low;
- working set and private memory move unexpectedly;
- repeated runs are highly inconsistent.

## Recommended follow-up tools

Possible tools include:

```text
CPU profiler
memory profiler
process dump
ETW or PerfView trace
dotnet-counters where supported
Windows Performance Recorder
application logs
WCF/CoreWCF tracing
dependency instrumentation
thread dump
```

The benchmark identifies where to look. These tools help determine why.

## Reporting conclusions defensibly

A strong conclusion describes:

```text
load profile
success and timeout conditions
latency result
throughput result
exact process metric
machine and sampling conditions
limitations
```

Example:

> At 50 concurrent requests, using the same contract, client, payload, binding, timeout, measured duration, local machine, and one-second sampling interval, CoreWCF achieved 30% higher successful throughput and 25% lower p95 latency while using 15% less average normalised process CPU. Failure and timeout counts were equal.

Avoid:

> CoreWCF is faster and uses less memory.

That statement does not identify the workload, latency measure, memory measure, reliability, or comparison conditions.

## Practical interpretation checklist

Before drawing a conclusion, ask:

- Were the runs equivalent?
- Were success, failure, and timeout counts comparable?
- Was the same timeout used?
- Was the same sampling interval used?
- Was process age reasonably comparable?
- Did the process remain alive?
- Is p99 based on enough requests?
- Are private memory and working set separate?
- Does lower CPU preserve throughput and latency?
- Does higher throughput preserve reliability?
- Is the pattern repeatable?
- Does the evidence indicate a symptom or establish a cause?
- Is profiling required?

## Final principle

```text
Use metrics to form and test hypotheses,
not to skip directly to a diagnosis.
```

`WcfPerformanceLab` can show that two hosts behave differently under equivalent conditions.

It can identify differences in:

```text
throughput
latency
reliability
CPU use
private memory
working set
thread count
process continuity
```

It does not, by itself, prove the internal reason for those differences.
