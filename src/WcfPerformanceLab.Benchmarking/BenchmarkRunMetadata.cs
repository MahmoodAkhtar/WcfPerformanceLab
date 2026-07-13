namespace WcfPerformanceLab.Benchmarking;

public sealed record BenchmarkRunMetadata
{
    public required string TargetName { get; init; }
    public required string HostingStack { get; init; }
    public required string TargetFramework { get; init; }
    public required string Binding { get; init; }
    public required string ContractStrategy { get; init; }

    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
    public string MachineName { get; init; } = Environment.MachineName;
    public string? Notes { get; init; }
}