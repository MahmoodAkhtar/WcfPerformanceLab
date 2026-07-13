namespace WcfPerformanceLab.Benchmarking;

public sealed record BenchmarkScenario
{
    public required string Name { get; init; }
    public required int Concurrency { get; init; }
    public required TimeSpan Duration { get; init; }
    public required TimeSpan WarmupDuration { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(5);
}