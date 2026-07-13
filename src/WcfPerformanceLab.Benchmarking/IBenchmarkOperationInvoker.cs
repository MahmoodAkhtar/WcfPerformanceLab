namespace WcfPerformanceLab.Benchmarking;

public interface IBenchmarkOperationInvoker
{
    Task InvokeAsync(BenchmarkScenario scenario, CancellationToken cancellationToken = default);
}