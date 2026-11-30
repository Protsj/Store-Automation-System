namespace StoreAutomatization.Infrastructure.Logging;

using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

/// <summary>
/// Data transfer object representing a formatted log line for the web console.
/// </summary>
public record LogEntryDto(string Timestamp, string Level, string Message);

/// <summary>
/// Thread-safe circular in-memory Serilog sink retaining the latest 250 log events.
/// </summary>
public class InMemoryLogSink : ILogEventSink
{
    public static ConcurrentQueue<LogEntryDto> Logs { get; } = new();
    private const int MaxLogs = 250;

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Enqueues an incoming Serilog event and trims older entries beyond MaxLogs.
    /// </summary>
    public void Emit(LogEvent logEvent)
    {
        var entry = new LogEntryDto(
            logEvent.Timestamp.ToString("HH:mm:ss"),
            logEvent.Level.ToString().ToUpperInvariant(),
            logEvent.RenderMessage()
        );

        Logs.Enqueue(entry);
        while (Logs.Count > MaxLogs)
            Logs.TryDequeue(out _);
    }
}
