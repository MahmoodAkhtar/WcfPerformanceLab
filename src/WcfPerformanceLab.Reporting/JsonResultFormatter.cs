using System.Text.Json;
using WcfPerformanceLab.Benchmarking;

namespace WcfPerformanceLab.Reporting;

public static class JsonResultFormatter 
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public static string Format(BenchmarkRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return JsonSerializer.Serialize(result, Options);
    }
}