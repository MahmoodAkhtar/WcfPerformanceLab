using System.ServiceModel;
using System.ServiceModel.Channels;
using WcfPerformanceLab.WcfClient;

namespace WcfPerformanceLab.WcfClient.Tests;

public sealed class BindingFactoryTests
{
    [Theory]
    [InlineData("basicHttpBinding")]
    [InlineData("BASICHTTPBINDING")]
    public void Create_returns_basic_http_binding_for_supported_basic_http_names(string bindingName)
    {
        var options = CreateOptions();

        var binding = Assert.IsType<BasicHttpBinding>(
            WcfBindingFactory.Create(CreateTarget(bindingName), options));

        Assert.Equal(BasicHttpSecurityMode.None, binding.Security.Mode);
        AssertCommonOptions(options, binding);
        Assert.Equal(options.MaxReceivedMessageSize, binding.MaxReceivedMessageSize);
    }

    [Theory]
    [InlineData("netTcpBinding")]
    [InlineData("NETTCPBINDING")]
    public void Create_returns_net_tcp_binding_for_supported_net_tcp_names(string bindingName)
    {
        var options = CreateOptions();

        var binding = Assert.IsType<NetTcpBinding>(
            WcfBindingFactory.Create(CreateTarget(bindingName), options));

        Assert.Equal(SecurityMode.None, binding.Security.Mode);
        AssertCommonOptions(options, binding);
        Assert.Equal(options.MaxReceivedMessageSize, binding.MaxReceivedMessageSize);
    }

    [Fact]
    public void Net_tcp_factory_applies_benchmark_specific_defaults()
    {
        var options = CreateOptions() with { MaxReceivedMessageSize = 16L * 1024L * 1024L };

        var binding = NetTcpBindingFactory.Create(options);

        Assert.Equal(SecurityMode.None, binding.Security.Mode);
        Assert.False(binding.ReliableSession.Enabled);
        Assert.Equal(16 * 1024 * 1024, binding.MaxBufferSize);
        Assert.Equal(512 * 1024, binding.MaxBufferPoolSize);
        Assert.Equal(32, binding.ReaderQuotas.MaxDepth);
        Assert.Equal(8192, binding.ReaderQuotas.MaxStringContentLength);
        Assert.Equal(16384, binding.ReaderQuotas.MaxArrayLength);
        Assert.Equal(4096, binding.ReaderQuotas.MaxBytesPerRead);
        Assert.Equal(16384, binding.ReaderQuotas.MaxNameTableCharCount);
        AssertCommonOptions(options, binding);
        Assert.Equal(options.MaxReceivedMessageSize, binding.MaxReceivedMessageSize);
    }

    [Fact]
    public void Net_tcp_factory_caps_buffer_size_to_int32_max_value()
    {
        var options = CreateOptions() with
        {
            MaxReceivedMessageSize = (long)int.MaxValue + 10
        };

        var binding = NetTcpBindingFactory.Create(options);

        Assert.Equal(int.MaxValue, binding.MaxBufferSize);
        Assert.Equal(options.MaxReceivedMessageSize, binding.MaxReceivedMessageSize);
    }

    [Fact]
    public void Factories_reject_null_and_unknown_inputs()
    {
        Assert.Throws<ArgumentNullException>(() => WcfBindingFactory.Create(null!, CreateOptions()));
        Assert.Throws<ArgumentNullException>(() => WcfBindingFactory.Create(CreateTarget("basicHttpBinding"), null!));
        Assert.Throws<ArgumentNullException>(() => NetTcpBindingFactory.Create(null!));

        var exception = Assert.Throws<NotSupportedException>(() =>
            WcfBindingFactory.Create(CreateTarget("wsHttpBinding"), CreateOptions()));

        Assert.Contains("wsHttpBinding", exception.Message);
    }

    private static void AssertCommonOptions(WcfClientOptions options, Binding binding)
    {
        Assert.Equal(options.OpenTimeout, binding.OpenTimeout);
        Assert.Equal(options.CloseTimeout, binding.CloseTimeout);
        Assert.Equal(options.SendTimeout, binding.SendTimeout);
        Assert.Equal(options.ReceiveTimeout, binding.ReceiveTimeout);
    }

    private static BenchmarkTarget CreateTarget(string bindingName)
    {
        return new BenchmarkTarget
        {
            Name = "Legacy WCF",
            EndpointUrl = new Uri("http://localhost:8081/CustomerService"),
            Binding = bindingName,
            ProcessName = "LegacyWcfHost"
        };
    }

    private static WcfClientOptions CreateOptions()
    {
        return new WcfClientOptions
        {
            OpenTimeout = TimeSpan.FromSeconds(1),
            CloseTimeout = TimeSpan.FromSeconds(2),
            SendTimeout = TimeSpan.FromSeconds(3),
            ReceiveTimeout = TimeSpan.FromSeconds(4),
            MaxReceivedMessageSize = 4096
        };
    }
}
