using System.ServiceModel;

namespace WcfPerformanceLab.WcfClient;

public sealed class WcfChannelInvoker<TContract> : IDisposable
    where TContract : class
{
    private readonly ChannelFactory<TContract> _channelFactory;

    public WcfChannelInvoker(BenchmarkTarget target, WcfClientOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        options ??= new WcfClientOptions();

        var binding = WcfBindingFactory.Create(target, options);
        var endpointAddress = new EndpointAddress(target.EndpointUrl);

        _channelFactory = new ChannelFactory<TContract>(binding, endpointAddress);
    }

    public async Task<TResult> InvokeAsync<TResult>(
        Func<TContract, TResult> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        cancellationToken.ThrowIfCancellationRequested();

        var channel = _channelFactory.CreateChannel();
        var communicationObject = (ICommunicationObject)channel;

        try
        {
            var result = await Task.Run(
                () => operation(channel),
                cancellationToken).ConfigureAwait(false);

            CloseOrAbort(communicationObject);

            return result;
        }
        catch
        {
            communicationObject.Abort();
            throw;
        }
    }

    public async Task InvokeAsync(
        Action<TContract> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await InvokeAsync(
            channel =>
            {
                operation(channel);
                return true;
            },
            cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        CloseOrAbort(_channelFactory);
    }

    private static void CloseOrAbort(ICommunicationObject communicationObject)
    {
        try
        {
            if (communicationObject.State == CommunicationState.Faulted)
            {
                communicationObject.Abort();
                return;
            }

            communicationObject.Close();
        }
        catch
        {
            communicationObject.Abort();
        }
    }
}