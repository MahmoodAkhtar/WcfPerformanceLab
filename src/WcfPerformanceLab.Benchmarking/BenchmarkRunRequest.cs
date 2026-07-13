using WcfPerformanceLab.Metrics;
using WcfPerformanceLab.WcfClient;

namespace WcfPerformanceLab.Benchmarking;

/// <summary>
/// Describes all inputs required to execute one benchmark run.
/// </summary>
/// <param name="Target">
/// The external service endpoint and local server process being benchmarked.
/// </param>
/// <param name="Scenario">
/// The workload configuration applied during the benchmark run.
/// </param>
/// <param name="Metadata">
/// The descriptive metadata recorded with the benchmark result.
/// </param>
/// <param name="ServerMetricOptions">
/// Optional configuration for sampling metrics from the target server process.
/// When <see langword="null"/>, server process metrics are not collected.
/// </param>
public sealed record BenchmarkRunRequest(
    BenchmarkTarget Target,
    BenchmarkScenario Scenario,
    BenchmarkRunMetadata Metadata,
    ServerProcessMetricOptions? ServerMetricOptions = null);