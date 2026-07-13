using System.ServiceModel;
using WcfPerformanceLab.WcfClient;

namespace WcfPerformanceLab.WcfClient.Tests;

public sealed class WcfChannelInvokerTests
{
    [Fact]
    public void Constructor_rejects_null_target()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new WcfChannelInvoker<ITestService>(null!));
    }

    [Fact]
    public void Constructor_rejects_targets_with_unsupported_bindings()
    {
        var exception = Assert.Throws<NotSupportedException>(() =>
            new WcfChannelInvoker<ITestService>(CreateTarget("wsHttpBinding")));

        Assert.Contains("wsHttpBinding", exception.Message);
    }

    [Fact]
    public async Task InvokeAsync_rejects_null_operations()
    {
        using var invoker = new WcfChannelInvoker<ITestService>(CreateTarget());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            invoker.InvokeAsync((Func<ITestService, string>)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            invoker.InvokeAsync((Action<ITestService>)null!));
    }

    [Fact]
    public async Task InvokeAsync_honours_cancellation_before_creating_a_channel()
    {
        using var invoker = new WcfChannelInvoker<ITestService>(CreateTarget());
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            invoker.InvokeAsync(_ => "not called", cancellation.Token));
    }

    [Fact]
    public async Task InvokeAsync_runs_result_operation_against_created_channel_proxy()
    {
        using var invoker = new WcfChannelInvoker<ITestService>(CreateTarget());
        ITestService? observedChannel = null;

        var result = await invoker.InvokeAsync(channel =>
        {
            observedChannel = channel;
            return "completed";
        });

        Assert.Equal("completed", result);
        Assert.NotNull(observedChannel);
    }

    [Fact]
    public async Task InvokeAsync_runs_action_operation_against_created_channel_proxy()
    {
        using var invoker = new WcfChannelInvoker<ITestService>(CreateTarget());
        ITestService? observedChannel = null;

        await invoker.InvokeAsync(channel =>
        {
            observedChannel = channel;
        });

        Assert.NotNull(observedChannel);
    }

    private static BenchmarkTarget CreateTarget(string binding = "basicHttpBinding")
    {
        return new BenchmarkTarget
        {
            Name = "Legacy WCF",
            EndpointUrl = new Uri("http://localhost:8081/CustomerService"),
            Binding = binding,
            ProcessName = "LegacyWcfHost"
        };
    }

    [ServiceContract]
    private interface ITestService
    {
        [OperationContract]
        string Ping();
    }
}
