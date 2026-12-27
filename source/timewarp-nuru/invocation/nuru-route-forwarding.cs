#region Purpose
// Core contract for forwarding a matched route to another process (a served app, TimeWarp.Nuru.Daemon).
#endregion

#region Design
// Core knows only the contract, so generated code can call it without referencing the daemon package.
// Generated route code calls NuruForwarding.TryForwardAsync after argv matching and type conversion and
// before behaviors and the handler: parse errors stay local, and behaviors run once, where the handler runs.
// RunHere means "run here"; the forwarder decides (no server, local mode, or this app is the server).
// Mode: Auto forwards when a server is reachable or the forwarder may start one, else runs here; Require
// (--daemon) forwards, starting the server if needed, and fails when that is not possible; Never
// (--no-daemon) always runs in this process. The flags are stripped only before a "--" separator.
// A request is either argv (Args; the server matches them with the same generated code, so parsing and
// conversion are identical; JsonArguments carries the resolved --json-args text, stdin and @path already
// read) or a binder call (Arguments: a JSON object the server binds with TryBind, invokes and renders, as
// an MCP tools/call does). Result: Output is console text and, for an argv call, everything the route
// printed; RenderedOutput is the text RenderAsync wrote for a binder call result, kept apart from console
// text and empty for an argv call. A forwarded result is replayed as standard output as is, then each
// standard error line.
// Only Completed carries a command exit code. NotStarted is safe to retry. LostAfterSending may already have changed state.
#endregion

namespace TimeWarp.Nuru;

public enum NuruForwardMode
{
  Auto = 0,

  Require = 1,

  Never = 2
}

public interface INuruRouteForwarder
{
  Task<NuruForwardResult> ForwardAsync(NuruApp nuruApp, NuruForwardRequest nuruForwardRequest, CancellationToken cancellationToken);
}

public sealed class NuruForwardRequest
{
  private NuruForwardRequest(string route, IReadOnlyList<string>? args, string? jsonArguments, NuruForwardMode nuruForwardMode)
  {
    Route = route;
    Args = args;
    JsonArguments = jsonArguments;
    NuruForwardMode = nuruForwardMode;
  }

  public string Route { get; }

  public IReadOnlyList<string>? Args { get; }

  public string? JsonArguments { get; }

  public NuruForwardMode NuruForwardMode { get; }

  public static NuruForwardRequest ForArgs(string route, IReadOnlyList<string> args, string? jsonArguments, NuruForwardMode nuruForwardMode)
  {
    ArgumentNullException.ThrowIfNull(route);
    ArgumentNullException.ThrowIfNull(args);
    return new NuruForwardRequest(route, [.. args], jsonArguments, nuruForwardMode);
  }

  public static NuruForwardRequest ForInvoke(string route, JsonElement arguments, NuruForwardMode nuruForwardMode = NuruForwardMode.Auto)
  {
    ArgumentNullException.ThrowIfNull(route);
    string json = arguments.ValueKind == JsonValueKind.Undefined ? "{}" : arguments.GetRawText();
    return new NuruForwardRequest(route, null, json, nuruForwardMode);
  }
}

public enum NuruForwardOutcome
{
  Completed,
  RunHere,
  NotStarted,
  LostAfterSending
}

public sealed record NuruForwardResult(int ExitCode, string Output, string ErrorOutput, string RenderedOutput = "")
{
  public NuruForwardOutcome NuruForwardOutcome { get; private init; } = NuruForwardOutcome.Completed;

  public static NuruForwardResult RunHere() => new(0, "", "") { NuruForwardOutcome = NuruForwardOutcome.RunHere };

  public static NuruForwardResult NotStarted(string message) =>
    new(1, "", message) { NuruForwardOutcome = NuruForwardOutcome.NotStarted };

  public static NuruForwardResult LostAfterSending(string message) =>
    new(1, "", message) { NuruForwardOutcome = NuruForwardOutcome.LostAfterSending };
}

[EditorBrowsable(EditorBrowsableState.Never)]
public static class NuruForwarding
{
  public const string DaemonFlag = "--daemon";

  public const string NoDaemonFlag = "--no-daemon";

  public static string[] PeelFlags(string[] args, out NuruForwardMode nuruForwardMode)
  {
    ArgumentNullException.ThrowIfNull(args);
    nuruForwardMode = NuruForwardMode.Auto;
    int separator = Array.IndexOf(args, "--");
    if (separator < 0)
      separator = args.Length;

    List<string>? kept = null;
    for (int i = 0; i < args.Length; i++)
    {
      string arg = args[i];
      bool isFlag = i < separator && (arg == DaemonFlag || arg == NoDaemonFlag);
      if (isFlag)
      {
        kept ??= [.. args[..i]];
        if (arg == NoDaemonFlag)
          nuruForwardMode = NuruForwardMode.Never;
        else if (nuruForwardMode != NuruForwardMode.Never)
          nuruForwardMode = NuruForwardMode.Require;
        continue;
      }

      kept?.Add(arg);
    }

    return kept is null ? args : [.. kept];
  }

  public static async Task<int?> TryForwardAsync(
    NuruApp nuruApp,
    string route,
    string[] args,
    string? jsonArguments,
    NuruForwardMode nuruForwardMode,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    if (nuruApp.NuruRouteForwarder is not INuruRouteForwarder nuruRouteForwarder || nuruForwardMode == NuruForwardMode.Never)
      return null;

    NuruForwardResult nuruForwardResult = await nuruRouteForwarder
      .ForwardAsync(nuruApp, NuruForwardRequest.ForArgs(route, args, jsonArguments, nuruForwardMode), cancellationToken)
      .ConfigureAwait(false);
    if (nuruForwardResult.NuruForwardOutcome == NuruForwardOutcome.RunHere)
      return null;

    WriteResult(nuruApp.Terminal, nuruForwardResult);
    return nuruForwardResult.ExitCode;
  }

  public static void WriteResult(ITerminal terminal, NuruForwardResult nuruForwardResult)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(nuruForwardResult);

    if (nuruForwardResult.Output.Length > 0)
      terminal.Write(nuruForwardResult.Output);
    if (nuruForwardResult.RenderedOutput.Length > 0)
      terminal.Write(nuruForwardResult.RenderedOutput);

    string error = nuruForwardResult.ErrorOutput.TrimEnd('\r', '\n');
    if (error.Length == 0)
      return;

    foreach (string line in error.Split('\n'))
      terminal.WriteErrorLine(line.TrimEnd('\r'));
  }
}
