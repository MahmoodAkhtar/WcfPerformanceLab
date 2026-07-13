namespace WcfPerformanceLab.WcfClient;

public sealed record WcfClientOptions
{
    public TimeSpan OpenTimeout { get; init; } = TimeSpan.FromSeconds(5);
    public TimeSpan CloseTimeout { get; init; } = TimeSpan.FromSeconds(5);
    public TimeSpan SendTimeout { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan ReceiveTimeout { get; init; } = TimeSpan.FromSeconds(30);

    public long MaxReceivedMessageSize { get; init; } = 1024 * 1024;
}