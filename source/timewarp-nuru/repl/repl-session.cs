#region Purpose
// Runs the interactive REPL loop, routing each entered line through the generated matcher via
// ReplCommandExecutor.
#endregion

#region Design
// Commands run through a ReplCommandExecutor delegate into the generated matcher, so the REPL needs no
// route table of its own. RunAsync runs and disposes a local instance; CurrentSession only mirrors
// it, so concurrent sessions cannot dispose each other. The in-flight command's token source is
// published for the Ctrl+C handler, which runs on another thread, and is owned by the executing
// method, not by Dispose. The session tells the app it owns Ctrl+C for the whole run, so a CLI
// RunAsync does not cancel the session token or start its termination timeout. Only executed
// commands set the exit code, so a piped script whose last command failed still exits non-zero.
// - CurrentSession is guaranteed non-null while REPL commands execute.
// - Dispose is idempotent; it unhooks the Ctrl+C handler. The goodbye message
//   is cosmetic and not part of the critical cleanup.
// - RunAsync clears CurrentSession only if it still points at this session, so a newer session is
//   never nulled.
// - Per-command token source is linked to the external token. External cancellation (host
//   shutdown) unwinds RunAsync; an OperationCanceledException not raised by the per-command
//   token (e.g. an HttpClient timeout) is an ordinary command failure, not a user cancel.
// - Ctrl+C on a running command reports cancellation, returns to the prompt, and exits 130
//   (128 + SIGINT). Cancellation is not a command failure, so ContinueOnError does not apply, and
//   it honors ShowExitCode/ShowTiming without the "Exiting REPL" text.
//   At a Linux prompt Ctrl+C copies the selection or cancels the line through the key binding.
//   Where the console raises a signal, idle Ctrl+C only prints a newline. Exit with `exit` or Ctrl+D.
//   The handler swallows a cancel racing with disposal and
//   exceptions thrown by user cancellation callbacks, since an unhandled exception on the console
//   event thread would kill the process. The field is unpublished before disposal so the handler
//   never cancels a disposed source (CA2213 is suppressed for that reason).
// - A general exception from a user command is caught at the command boundary (CA1031 suppressed)
//   so it cannot tear down the interactive session.
// - One reader per interactive session preserves the kill ring and overwrite mode across prompts.
// - Input: built-ins (exit, clear, history) are handled before the route matcher and are not
//   added to history. With redirected stdin or an unusable console, the key-driven reader is
//   replaced by whole-line reads (null means EOF) instead of crashing in ReadKey.
// - EOF (Ctrl+D on Unix, Ctrl+Z on Windows), exit/quit, blank lines, and built-ins leave the exit
//   code alone; an unusable console reports its error and returns failure.
#endregion

namespace TimeWarp.Nuru;

public delegate Task<int> ReplCommandExecutor(NuruApp nuruApp, string[] args, CancellationToken cancellationToken);

public sealed class ReplSession : IDisposable
{
  private readonly ILoggerFactory? LoggerFactory;
  private readonly NuruApp NuruApp;
  private readonly ReplOptions ReplOptions;
  private readonly ReplHistory ReplHistory;
  private readonly IShellCompletionProvider ShellCompletionProvider;
  private readonly ReplCommandExecutor ReplCommandExecutor;
  private readonly ITerminal Terminal;
  private readonly ReplCommands ReplCommands;
  private bool Running;
  private bool InputUnavailable;
  private bool Disposed;

  private ReplConsoleReader? ReplConsoleReader;

#pragma warning disable CA2213
  private volatile CancellationTokenSource? CurrentCommandCancellationTokenSource;
#pragma warning restore CA2213

  public static ReplSession? CurrentReplSession { get; private set; }

  internal ReplCommands GetCommands() => ReplCommands;

  internal ReplSession(
    NuruApp nuruApp,
    ReplOptions replOptions,
    IShellCompletionProvider shellCompletionProvider,
    ReplCommandExecutor replCommandExecutor,
    ILoggerFactory? loggerFactory)
  {
    NuruApp = nuruApp ?? throw new ArgumentNullException(nameof(nuruApp));
    ReplOptions = replOptions ?? new ReplOptions();
    ShellCompletionProvider = shellCompletionProvider ?? EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider;
    ReplCommandExecutor = replCommandExecutor ?? throw new ArgumentNullException(nameof(replCommandExecutor));
    LoggerFactory = loggerFactory;
    Terminal = nuruApp.Terminal;

    ReplHistory = new ReplHistory(ReplOptions, Terminal);
    ReplCommands = new ReplCommands(this, Terminal, ReplHistory);
  }

  public void Dispose()
  {
    if (Disposed) return;

    Terminal.CancelKeyPress -= OnCancelKeyPress;

    Disposed = true;
  }

  public static async Task<int> RunAsync(
    NuruApp nuruApp,
    ReplOptions replOptions,
    IShellCompletionProvider shellCompletionProvider,
    ReplCommandExecutor replCommandExecutor,
    ILoggerFactory? loggerFactory,
    CancellationToken cancellationToken = default)
  {
    ReplSession replSession = new(nuruApp, replOptions, shellCompletionProvider, replCommandExecutor, loggerFactory);
    CurrentReplSession = replSession;
    nuruApp.EnterReplCancellation();

    try
    {
      return await replSession.RunInstanceAsync(cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      nuruApp.ExitReplCancellation();

      replSession.Dispose();

      if (ReferenceEquals(CurrentReplSession, replSession))
      {
        CurrentReplSession = null;
      }
    }
  }

  private async Task<int> RunInstanceAsync(CancellationToken cancellationToken = default)
  {
    InitializeRepl();

    int result = await ProcessCommandLoopAsync(cancellationToken).ConfigureAwait(false);

    CleanupRepl();

    return result;
  }

  private void InitializeRepl()
  {
    Running = true;

    if (!string.IsNullOrEmpty(ReplOptions.WelcomeMessage))
      Terminal.WriteLine(ReplOptions.WelcomeMessage);

    if (ReplOptions.PersistHistory) ReplHistory.Load();

    Terminal.CancelKeyPress += OnCancelKeyPress;
  }

  private async Task<int> ProcessCommandLoopAsync(CancellationToken cancellationToken)
  {
    int lastExitCode = 0;

    while (Running && !cancellationToken.IsCancellationRequested)
    {
      int? exitCode = await ProcessSingleCommandAsync(cancellationToken).ConfigureAwait(false);
      if (exitCode is not null) lastExitCode = exitCode.Value;
    }

    return lastExitCode;
  }

  private async Task<int?> ProcessSingleCommandAsync(CancellationToken cancellationToken)
  {
    string? input = await ReadCommandInputAsync().ConfigureAwait(false);

    if (input is null)
    {
      if (InputUnavailable) return 1;

      await Terminal.WriteLineAsync().ConfigureAwait(false);
      Running = false;
      return null;
    }

    string trimmedInput = input.Trim();
    if (string.IsNullOrEmpty(trimmedInput)) return null;

    string[] args = CommandLineParser.Parse(trimmedInput);
    if (args.Length == 0) return null;

    if (HandleReplBuiltIn(args)) return null;

    ReplHistory.Add(trimmedInput);

    return await ExecuteCommandAsync(args, cancellationToken).ConfigureAwait(false);
  }

  private bool HandleReplBuiltIn(string[] args)
  {
    if (args is ["exit"] or ["quit"] or ["q"])
    {
      Running = false;
      return true;
    }

    if (args is ["clear"] or ["cls"])
    {
      Terminal.Clear();
      return true;
    }

    if (args is ["history"])
    {
      ReplCommands.ShowHistory();
      return true;
    }

    if (args is ["clear-history"])
    {
      ReplCommands.ClearHistory();
      return true;
    }

    if (args.Length > 0 && args[0] == "key-bindings")
    {
      string profileName = ReplConsoleReader?.ProfileName
        ?? (ReplOptions.KeyBindingProfile as IKeyBindingProfile)?.Name
        ?? ReplOptions.KeyBindingProfileName;
      ReplCommands.ShowKeyBindings(args, profileName);
      return true;
    }

    return false;
  }

  private async Task<string?> ReadCommandInputAsync()
  {
    if (ReplOptions.EnableArrowHistory && !Terminal.IsInputRedirected)
    {
      ReplConsoleReader ??= new(
        ReplHistory.AsReadOnly,
        ShellCompletionProvider,
        ReplOptions,
        LoggerFactory,
        Terminal,
        NuruApp.CompletionSourceRegistry);

      try
      {
        return await ReplConsoleReader.ReadLineAsync(ReplOptions.Prompt).ConfigureAwait(false);
      }
      catch (InvalidOperationException)
      {
        await Terminal.WriteErrorLineAsync("REPL: interactive input is unavailable (console input is redirected or absent).").ConfigureAwait(false);
        Running = false;
        InputUnavailable = true;
        return null;
      }
    }

    Terminal.Write(PromptFormatter.Format(ReplOptions));
    return Terminal.ReadLine();
  }

  private async Task<int> ExecuteCommandAsync(string[] args, CancellationToken cancellationToken)
  {
    Stopwatch stopwatch = Stopwatch.StartNew();

    using CancellationTokenSource commandCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    CurrentCommandCancellationTokenSource = commandCancellationTokenSource;

    try
    {
      int exitCode = await ReplCommandExecutor(NuruApp, args, commandCancellationTokenSource.Token).ConfigureAwait(false);
      stopwatch.Stop();

      DisplayCommandResult(exitCode, stopwatch.ElapsedMilliseconds, success: true);

      if (!ReplOptions.ContinueOnError && exitCode != 0)
      {
        Running = false;
      }

      return exitCode;
    }
    catch (OperationCanceledException operationCanceledException)
    {
      if (cancellationToken.IsCancellationRequested)
      {
        throw;
      }

      if (!commandCancellationTokenSource.IsCancellationRequested)
      {
        return HandleCommandException(stopwatch, operationCanceledException);
      }

      stopwatch.Stop();
      string message = "Command cancelled";
      await Terminal.WriteErrorLineAsync(ReplOptions.EnableColors ? message.Yellow() : message).ConfigureAwait(false);

      if (ReplOptions.ShowExitCode)
      {
        string text = "Exit code: 130";
        await Terminal.WriteLineAsync(ReplOptions.EnableColors ? text.Gray() : text).ConfigureAwait(false);
      }

      if (ReplOptions.ShowTiming)
      {
        string text = $"({stopwatch.ElapsedMilliseconds}ms)";
        await Terminal.WriteLineAsync(ReplOptions.EnableColors ? text.Gray() : text).ConfigureAwait(false);
      }

      return 130;
    }
#pragma warning disable CA1031 // Do not catch general exception types — the REPL is a command
    catch (Exception exception)
    {
      return HandleCommandException(stopwatch, exception);
    }
#pragma warning restore CA1031
    finally
    {
      CurrentCommandCancellationTokenSource = null;
    }
  }

  private int HandleCommandException(Stopwatch stopwatch, Exception exception)
  {
    stopwatch.Stop();
    DisplayCommandResult(1, stopwatch.ElapsedMilliseconds, success: false, exception.Message);

    if (!ReplOptions.ContinueOnError) Running = false;

    return 1;
  }

  private void DisplayCommandResult(int exitCode, long elapsedMs, bool success, string? errorMessage = null)
  {
    if (ReplOptions.ShowExitCode && success)
    {
      string text = $"Exit code: {exitCode}";
      Terminal.WriteLine(ReplOptions.EnableColors ? text.Gray() : text);
    }

    if (ReplOptions.ShowTiming)
    {
      string text = $"({elapsedMs}ms)";
      Terminal.WriteLine(ReplOptions.EnableColors ? text.Gray() : text);
    }

    if (!success)
    {
      string message = errorMessage ?? $"Command failed with exit code {exitCode}";
      Terminal.WriteErrorLine(ReplOptions.EnableColors ? message.Red() : message);
    }
    else if (!ReplOptions.ContinueOnError && exitCode != 0)
    {
      string message = $"Command failed with exit code {exitCode}. Exiting REPL.";
      Terminal.WriteErrorLine(ReplOptions.EnableColors ? message.Red() : message);
    }
  }

  private void CleanupRepl()
  {
    Dispose();

    if (!string.IsNullOrEmpty(ReplOptions.GoodbyeMessage))
      Terminal.WriteLine(ReplOptions.GoodbyeMessage);
  }

  private void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs consoleCancelEventArgs)
  {
    consoleCancelEventArgs.Cancel = true;

    CancellationTokenSource? commandCancellationTokenSource = CurrentCommandCancellationTokenSource;
    if (commandCancellationTokenSource is not null)
    {
      try
      {
        commandCancellationTokenSource.Cancel();
      }
      catch (ObjectDisposedException)
      {
      }
      catch (AggregateException)
      {
      }
    }

    Terminal.WriteLine();
  }
}
