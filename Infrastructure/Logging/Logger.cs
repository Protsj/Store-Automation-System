namespace StoreAutomatization.Infrastructure.Logging;

using Serilog;
using Serilog.Formatting.Compact;

/// <summary>
/// Static wrapper around Serilog configuring console and in-memory sinks.
/// </summary>
public static class Logger
{
    /// <summary>
    /// Initializes Serilog with InMemoryLogSink and environment-aware console formatting.
    /// </summary>
    public static void Initialize()
    {
        bool isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";

        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Sink(new InMemoryLogSink());

        if (isDocker)
            loggerConfig.WriteTo.Console(new CompactJsonFormatter());
        else
        {
            loggerConfig.WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code
            );
        }
        Log.Logger = loggerConfig.CreateLogger();
    }

    /////////////////////////////////////////////////////////////////////////////////

    /// <summary>
    /// Writes an informational audit message to the log pipeline.
    /// </summary>
    public static void LogInfo(string messageTemplate, params object[] propertyValues)
    {
        Log.Information(messageTemplate, propertyValues);
    }

    /// <summary>
    /// Writes an error message to the log pipeline.
    /// </summary>
    public static void LogError(string messageTemplate, params object[] propertyValues)
    {
        Log.Error(messageTemplate, propertyValues);
    }

    /// <summary>
    /// Flushes and closes the active Serilog pipeline on application shutdown.
    /// </summary>
    public static void Close()
    {
        Log.CloseAndFlush();
    }
}
