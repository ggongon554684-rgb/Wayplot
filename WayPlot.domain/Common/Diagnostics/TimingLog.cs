using System.Diagnostics;

namespace WayPlot.domain.Common.Diagnostics;

/// <summary>
/// Routes domain diagnostics to the host logger. The desktop app wires this to AppLog.Info at startup;
/// other hosts can leave it unset. It never affects service results.
/// </summary>
public static class TimingLog
{
    public static Action<string>? Info { get; set; }

    public static async Task<T> Run<T>(string operation, Func<Task<T>> action)
    {
        var stopwatch = Stopwatch.StartNew();
        Info?.Invoke($"{operation}: start");
        try
        {
            return await action();
        }
        finally
        {
            stopwatch.Stop();
            Info?.Invoke($"{operation}: finished in {stopwatch.ElapsedMilliseconds} ms");
        }
    }
}
