namespace WcfPerformanceLab.Benchmarking;

public sealed class DelegateBenchmarkOperationInvoker : IBenchmarkOperationInvoker
{
    private readonly Func<BenchmarkScenario, CancellationToken, Task> _invokeAsync;

    public DelegateBenchmarkOperationInvoker(Func<BenchmarkScenario, CancellationToken, Task> invokeAsync)
    {
        _invokeAsync = invokeAsync ?? throw new ArgumentNullException(nameof(invokeAsync));
    }

    public Task InvokeAsync(BenchmarkScenario scenario, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        return _invokeAsync(scenario, cancellationToken);
    }
}