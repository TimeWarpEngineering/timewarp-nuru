namespace TimeWarp.Nuru.Generators;

#region Purpose
// Compile-time snapshot of HelpOptions extracted from ConfigureHelp(Action<>).
#endregion

#region Design
// Properties mirror TimeWarp.Nuru.HelpOptions (filtering), not the unused ShowHeader /
// ShowUsage layout flags that never reached HelpEmitter. Defaults match HelpOptions:
// per-command help routes, REPL commands, and completion routes are hidden unless opted in.
// - `ExcludePatternsEquatableArray` are wildcard patterns that hide matching command rows.
#endregion

public sealed record HelpModel(
  bool ShowPerCommandHelpRoutes,
  bool ShowReplCommandsInCli,
  bool ShowCompletionRoutes,
  EquatableArray<string> ExcludePatternsEquatableArray)
{
  public static readonly HelpModel DefaultHelpModel = new(
    ShowPerCommandHelpRoutes: false,
    ShowReplCommandsInCli: false,
    ShowCompletionRoutes: false,
    ExcludePatternsEquatableArray: []);
}
