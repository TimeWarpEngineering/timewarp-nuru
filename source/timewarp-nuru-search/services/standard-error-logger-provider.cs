namespace TimeWarp.Nuru.Search.Services;

#region Purpose
// Writes log entries to stderr so stdout stays results-only; without a provider, every warning and
// error (why a CLI did not index, why a search failed) would go to a NullLogger.
#endregion

#region Design
// Writes synchronously through TimeWarpTerminal.Default (System.Console is banned) instead of using
// the console logger: the generated logger factory is a static field that is never disposed, and the
// console logger's background queue can drop the last entries when the process exits right after
// logging. One line per entry, "level: message", plus the exception when there is one. The minimum
// level is set by the AddLogging builder, not here.
#endregion

internal sealed class StandardErrorLoggerProvider : ILoggerProvider
{
  public ILogger CreateLogger(string categoryName) => StandardErrorLogger.SharedStandardErrorLogger;

  public void Dispose() { }

  private sealed class StandardErrorLogger : ILogger
  {
    internal static readonly StandardErrorLogger SharedStandardErrorLogger = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      ArgumentNullException.ThrowIfNull(formatter);
      if (!IsEnabled(logLevel))
        return;

      string message = formatter(state, exception);
      string line = exception is null
        ? $"{FormatLevel(logLevel)}: {message}"
        : $"{FormatLevel(logLevel)}: {message}{Environment.NewLine}{exception}";

      TimeWarpTerminal.Default.WriteErrorLine(line);
    }

    private static string FormatLevel(LogLevel logLevel) => logLevel switch
    {
      LogLevel.Trace => "trace",
      LogLevel.Debug => "debug",
      LogLevel.Information => "info",
      LogLevel.Warning => "warning",
      LogLevel.Error => "error",
      LogLevel.Critical => "critical",
      _ => logLevel.ToString().ToLowerInvariant()
    };
  }
}
