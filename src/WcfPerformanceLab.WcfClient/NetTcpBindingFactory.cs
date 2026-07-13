using System.ServiceModel;

namespace WcfPerformanceLab.WcfClient;

public static class NetTcpBindingFactory
{
    public static NetTcpBinding Create(WcfClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new NetTcpBinding(SecurityMode.None)
        {
            OpenTimeout = options.OpenTimeout,
            CloseTimeout = options.CloseTimeout,
            SendTimeout = options.SendTimeout,
            ReceiveTimeout = options.ReceiveTimeout,
            MaxReceivedMessageSize = options.MaxReceivedMessageSize,

            // Sensible benchmark defaults.
            MaxBufferSize = checked((int)Math.Min(options.MaxReceivedMessageSize, int.MaxValue)),
            MaxBufferPoolSize = 512 * 1024,

            ReaderQuotas =
            {
                MaxDepth = 32,
                MaxStringContentLength = 8192,
                MaxArrayLength = 16384,
                MaxBytesPerRead = 4096,
                MaxNameTableCharCount = 16384
            },

            ReliableSession =
            {
                Enabled = false
            }
        };
    }
}