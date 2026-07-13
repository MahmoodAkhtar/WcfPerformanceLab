using System.ServiceModel;
using System.ServiceModel.Channels;

namespace WcfPerformanceLab.WcfClient;

public static class WcfBindingFactory
{
    public static Binding Create(BenchmarkTarget target, WcfClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(options);

        return target.Binding.ToLowerInvariant() switch
        {
            "basichttpbinding" => CreateBasicHttpBinding(options),
            "nettcpbinding" => CreateNetTcpBinding(options),

            _ => throw new NotSupportedException(
                $"Binding '{target.Binding}' is not supported yet.")
        };
    }

    private static BasicHttpBinding CreateBasicHttpBinding(WcfClientOptions options)
    {
        return new BasicHttpBinding(BasicHttpSecurityMode.None)
        {
            OpenTimeout = options.OpenTimeout,
            CloseTimeout = options.CloseTimeout,
            SendTimeout = options.SendTimeout,
            ReceiveTimeout = options.ReceiveTimeout,
            MaxReceivedMessageSize = options.MaxReceivedMessageSize
        };
    }

    private static NetTcpBinding CreateNetTcpBinding(WcfClientOptions options)
    {
        return new NetTcpBinding(SecurityMode.None)
        {
            OpenTimeout = options.OpenTimeout,
            CloseTimeout = options.CloseTimeout,
            SendTimeout = options.SendTimeout,
            ReceiveTimeout = options.ReceiveTimeout,
            MaxReceivedMessageSize = options.MaxReceivedMessageSize
        };
    }
}