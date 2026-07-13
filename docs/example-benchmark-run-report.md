# Legacy WCF benchmark report

## Run overview

| Field | Value |
|---|---:|
| Target | Legacy WCF |
| Hosting stack | System.ServiceModel |
| Target framework | net48 |
| Binding | basicHttpBinding |
| Contract strategy | shared contract assembly |
| Started at | 2026-07-10T12:00:00.0000000+00:00 |
| Machine | build-agent |
| Notes | baseline |

## Workload

| Metric | Value |
|---|---:|
| Scenario | GetCustomer |
| Concurrency | 4 workers |
| Warm-up duration | 1.00 seconds |
| Configured measured duration | 10.00 seconds |
| Actual measured duration | 2.00 seconds |
| Request timeout | 2.00 seconds |

## Request outcomes

| Metric | Value |
|---|---:|
| Requests attempted | 3 |
| Successful requests | 1 |
| Failed requests | 1 |
| Timed-out requests | 1 |
| Successful requests/sec | 0.50 |

## Successful-request latency

Latency values include successful requests only.

| Metric | Value |
|---|---:|
| Minimum | 10.00 ms |
| Average | 25.00 ms |
| p50 | 20.00 ms |
| p95 | 42.50 ms |
| p99 | 42.50 ms |
| Maximum | 42.50 ms |

## Server-process metrics

These values apply to the monitored server process, not the whole machine.

| Metric | Value |
|---|---:|
| Sample count | 1 |
| Average process CPU | 12.50% |
| Peak process CPU | 12.50% |
| Average private memory | 96.00 MB |
| Peak private memory | 96.00 MB |
| Average working-set memory | 128.00 MB |
| Peak working-set memory | 128.00 MB |
| Average thread count | 24.00 |
| Peak thread count | 24 |
| Process uptime at first sample | 300.00 seconds |
| Process uptime at last sample | 300.00 seconds |

CPU is normalised across all logical processors. Private memory and working-set memory are different measurements and should be interpreted separately.
