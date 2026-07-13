namespace WcfPerformanceLab.WcfClient;

public sealed record BenchmarkTarget
{
    public required string Name { get; init; }
    public required Uri EndpointUrl { get; init; }
    public required string Binding { get; init; }

    public string? ProcessName { get; init; }
}