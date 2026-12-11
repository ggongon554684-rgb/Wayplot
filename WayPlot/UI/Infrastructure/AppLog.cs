using System.Diagnostics;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Diagnostics;

namespace WayPlot.UI.Infrastructure;

/// <summary>
/// Tiny file logger so swallowed exceptions and slow screen loads leave a trace.
/// Writes to %LocalAppData%\WayPlot\logs\wayplot.log. Never throws.
/// </summary>
public static class AppLog
{
    /// <summary>UI load guard. Diagnoses a stall; it is not used to make slow calls succeed.</summary>
    public static readonly TimeSpan ScreenLoadTimeout = TimeSpan.FromSeconds(15);

    private static readonly object Gate = new();
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WayPlot", "logs", "wayplot.log");

    public static void Info(string message) => Write("INFO ", message);

    public static async Task TimeAsync(string operation, Func<Task> action)
    {
        var stopwatch = Stopwatch.StartNew();
        Info($"{operation}: start");
        try
        {
            await action();
        }
        finally
        {
            stopwatch.Stop();
            Info($"{operation}: finished in {stopwatch.ElapsedMilliseconds} ms");
        }
    }

    public static async Task<T> TimeAsync<T>(string operation, Func<Task<T>> action)
    {
        var stopwatch = Stopwatch.StartNew();
        Info($"{operation}: start");
        try
        {
            return await action();
        }
        finally
        {
            stopwatch.Stop();
            Info($"{operation}: finished in {stopwatch.ElapsedMilliseconds} ms");
        }
    }

    public static async Task<bool> TimeAsync(string operation, Func<Task> action, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        Info($"{operation}: start");
        var task = action();
        var completed = await Task.WhenAny(task, Task.Delay(timeout));
        if (completed != task)
        {
            stopwatch.Stop();
            Info($"{operation}: timed out after {stopwatch.ElapsedMilliseconds} ms");
            ObserveFault(operation, task);
            return false;
        }

        await task;
        stopwatch.Stop();
        Info($"{operation}: finished in {stopwatch.ElapsedMilliseconds} ms");
        return true;
    }

    public static async Task<(bool Completed, T? Value)> TimeAsync<T>(
        string operation, Func<Task<T>> action, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        Info($"{operation}: start");
        var task = action();
        var completed = await Task.WhenAny(task, Task.Delay(timeout));
        if (completed != task)
        {
            stopwatch.Stop();
            Info($"{operation}: timed out after {stopwatch.ElapsedMilliseconds} ms");
            ObserveFault(operation, task);
            return (false, default);
        }

        var value = await task;
        stopwatch.Stop();
        Info($"{operation}: finished in {stopwatch.ElapsedMilliseconds} ms");
        return (true, value);
    }

    public static void Error(string where, Exception ex) =>
        Write("ERROR", $"{where}: {SensitiveValueRedactor.Redact(ex.ToString())}");

    private static void ObserveFault(string operation, Task task) =>
        _ = task.ContinueWith(
            completed => Error(operation, completed.Exception!),
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} [{Environment.CurrentManagedThreadId}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never break the app.
        }
    }
}
