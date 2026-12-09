#region Purpose
// InterceptorEmitter partial: built-in flag, MCP, serve, completion, interactive and no-match emission.
#endregion

#region Design
// - Built-in flag checks run most specific first: `--capabilities` with `--search` and `--group-filter`
//   (either order), then `--search` alone, then `--group-filter`, then plain `--capabilities`;
//   `--install-completion --dry-run` is checked before plain `--install-completion`.
// - `--version` is shared across apps (assembly-level) and `--help`, `--version`, `--capabilities` are always
//   available; `--check-updates`, mcp, serve and completion routes are opt-in.
// - The interactive flag check runs before user routes so catch-all routes cannot intercept it, and also
//   handles AutoStartWhenEmpty.
// - Completion routes: `__complete {index} {*words}` is the callback for shell scripts,
//   `--generate-completion {shell}` prints the script, and `--install-completion {shell?}` installs it.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private static void EmitBuiltInFlags(StringBuilder sb, AppModel app, string methodSuffix)
  {
    if (app.HasHelp)
    {
      sb.AppendLine("    // Built-in: --help");
      sb.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.HelpForms.Select(f => $"\"{f}\""))}])");
      sb.AppendLine("    {");
      sb.AppendLine($"      PrintHelp{methodSuffix}(app.Terminal);");
      sb.AppendLine("      return 0;");
      sb.AppendLine("    }");
      sb.AppendLine();
    }

    sb.AppendLine("    // Built-in: --version");
    sb.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.VersionForms.Select(f => $"\"{f}\""))}])");
    sb.AppendLine("    {");
    sb.AppendLine("      PrintVersion(app.Terminal);");
    sb.AppendLine("      return 0;");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --capabilities --search <query> --group-filter <group>");
    sb.AppendLine("    if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\") && (routeArgs[3] == \"--group-filter\" || routeArgs[3] == \"-g\"))");
    sb.AppendLine("    {");
    sb.AppendLine($"      return await SearchCapabilitiesAsync{methodSuffix}(app.Terminal, query: routeArgs[2], groupFilter: routeArgs[4]).ConfigureAwait(false);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --capabilities --group-filter <group> --search <query>");
    sb.AppendLine("    if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\") && (routeArgs[3] == \"--search\" || routeArgs[3] == \"-s\"))");
    sb.AppendLine("    {");
    sb.AppendLine($"      return await SearchCapabilitiesAsync{methodSuffix}(app.Terminal, query: routeArgs[4], groupFilter: routeArgs[2]).ConfigureAwait(false);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --capabilities --search <query>");
    sb.AppendLine("    if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\"))");
    sb.AppendLine("    {");
    sb.AppendLine($"      return await SearchCapabilitiesAsync{methodSuffix}(app.Terminal, query: routeArgs[2]).ConfigureAwait(false);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --capabilities with --group-filter (for AI tools)");
    sb.AppendLine("    if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\"))");
    sb.AppendLine("    {");
    sb.AppendLine($"      PrintCapabilities{methodSuffix}(app.Terminal, groupFilter: routeArgs[2]);");
    sb.AppendLine("      return 0;");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --capabilities (for AI tools)");
    sb.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.CapabilitiesForms.Select(f => $"\"{f}\""))}])");
    sb.AppendLine("    {");
    sb.AppendLine($"      PrintCapabilities{methodSuffix}(app.Terminal);");
    sb.AppendLine("      return 0;");
    sb.AppendLine("    }");
    sb.AppendLine();

    if (app.HasCheckUpdatesRoute)
    {
      sb.AppendLine("    // Built-in: --check-updates (opt-in via AddCheckUpdatesRoute())");
      sb.AppendLine("    if (routeArgs is [\"--check-updates\"])");
      sb.AppendLine("    {");
      sb.AppendLine("      await CheckForUpdatesAsync(app.Terminal).ConfigureAwait(false);");
      sb.AppendLine("      return 0;");
      sb.AppendLine("    }");
      sb.AppendLine();
    }

    if (app.McpRoute is McpRouteModel mcpRoute)
    {
      EmitMcpRoute(sb, mcpRoute);
    }

    if (app.ServeRoute is not null)
    {
      EmitServeRoute(sb, methodSuffix);
    }

    if (app.HasCompletion)
    {
      EmitCompletionRoutes(sb, methodSuffix);
    }
  }

  private static void EmitMcpRoute(StringBuilder sb, McpRouteModel mcpRoute)
  {
    string instructions = mcpRoute.Instructions is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(mcpRoute.Instructions)}\"";
    string groupFilter = mcpRoute.GroupFilter is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(mcpRoute.GroupFilter)}\"";

    sb.AppendLine("    // Built-in: mcp (opt-in via AddMcpRoute())");
    sb.AppendLine($"    if (routeArgs is [\"{BuiltInFlags.McpRouteForm}\"])");
    sb.AppendLine("    {");
    sb.AppendLine("      global::TimeWarp.Nuru.McpHost.NuruMcpHostOptions __mcpOptions = new()");
    sb.AppendLine("      {");
    sb.AppendLine($"        Instructions = {instructions},");
    sb.AppendLine($"        GroupFilter = {groupFilter},");
    sb.AppendLine($"        ContentFormat = (global::TimeWarp.Nuru.McpHost.NuruMcpContentFormat){mcpRoute.ContentFormat.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    sb.AppendLine("      };");
    sb.AppendLine("      return await global::TimeWarp.Nuru.McpHost.NuruMcpServer.RunStdioAsync(app, __mcpOptions, cancellationToken).ConfigureAwait(false);");
    sb.AppendLine("    }");
    sb.AppendLine();
  }

  private static void EmitServeRoute(StringBuilder sb, string methodSuffix)
  {
    string form = BuiltInFlags.ServeRouteForm;
    sb.AppendLine("    // Built-in: serve, serve --status, serve --stop (opt-in via AddServeRoute())");
    sb.AppendLine($"    if (routeArgs is [\"{form}\"])");
    sb.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.RunAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    sb.AppendLine($"    if (routeArgs is [\"{form}\", \"--status\"])");
    sb.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.StatusAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    sb.AppendLine($"    if (routeArgs is [\"{form}\", \"--stop\"])");
    sb.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.StopAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    sb.AppendLine();
  }

  private static void EmitCompletionRoutes(StringBuilder sb, string methodSuffix)
  {
    sb.AppendLine("    // Built-in: __complete (shell completion callback)");
    sb.AppendLine("    if (routeArgs.Length >= 2 && routeArgs[0] == \"__complete\" && int.TryParse(routeArgs[1], out int completionIndex))");
    sb.AppendLine("    {");
    sb.AppendLine("      string[] completionWords = routeArgs.Length > 2 ? routeArgs[2..] : [];");
    sb.AppendLine("      var completionContext = new global::TimeWarp.Nuru.CompletionContext(completionWords, completionIndex);");
    sb.AppendLine("      return global::TimeWarp.Nuru.DynamicCompletionHandler.HandleCompletion(completionContext, app.CompletionSourceRegistry, app.ShellCompletionProvider ?? global::TimeWarp.Nuru.EmptyShellCompletionProvider.Instance, app.Terminal);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --generate-completion (generates shell script)");
    sb.AppendLine("    if (routeArgs is [\"--generate-completion\", var genShell])");
    sb.AppendLine("    {");
    sb.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    sb.AppendLine("      string script = genShell.ToLowerInvariant() switch");
    sb.AppendLine("      {");
    sb.AppendLine("        \"bash\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateBash(appName),");
    sb.AppendLine("        \"zsh\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateZsh(appName),");
    sb.AppendLine("        \"fish\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateFish(appName),");
    sb.AppendLine("        \"pwsh\" or \"powershell\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GeneratePowerShell(appName),");
    sb.AppendLine("        _ => throw new global::System.ArgumentException($\"Unknown shell: {genShell}. Supported: bash, zsh, fish, pwsh\")");
    sb.AppendLine("      };");
    sb.AppendLine("      await app.Terminal.WriteLineAsync(script).ConfigureAwait(false);");
    sb.AppendLine("      return 0;");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --install-completion --dry-run (preview installation)");
    sb.AppendLine("    if (routeArgs is [\"--install-completion\", \"--dry-run\"])");
    sb.AppendLine("    {");
    sb.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    sb.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, null, dryRun: true);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    if (routeArgs is [\"--install-completion\", \"--dry-run\", var dryRunShell])");
    sb.AppendLine("    {");
    sb.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    sb.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, dryRunShell, dryRun: true);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    // Built-in: --install-completion (installs shell script)");
    sb.AppendLine("    if (routeArgs is [\"--install-completion\"])");
    sb.AppendLine("    {");
    sb.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    sb.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, null, dryRun: false);");
    sb.AppendLine("    }");
    sb.AppendLine();

    sb.AppendLine("    if (routeArgs is [\"--install-completion\", var installShell])");
    sb.AppendLine("    {");
    sb.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    sb.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, installShell, dryRun: false);");
    sb.AppendLine("    }");
    sb.AppendLine();
  }

  private static void EmitInteractiveFlag(StringBuilder sb, AppModel app, string methodSuffix)
  {
    if (app.HasRepl)
    {
      bool autoStartWhenEmpty = app.ReplOptions?.AutoStartWhenEmpty ?? false;

      sb.AppendLine("    // Built-in: --interactive / -i (REPL mode, opt-in via AddRepl())");
      sb.AppendLine("    // Emitted BEFORE user routes so catch-all routes don't intercept it");
      sb.AppendLine("    if (routeArgs is [\"--interactive\"] or [\"-i\"])");
      sb.AppendLine("    {");
      sb.AppendLine($"      return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
      sb.AppendLine("    }");
      sb.AppendLine();

      if (autoStartWhenEmpty)
      {
        sb.AppendLine("    // Auto-start REPL when no arguments provided (AutoStartWhenEmpty = true)");
        sb.AppendLine("    if (routeArgs.Length == 0)");
        sb.AppendLine("    {");
        sb.AppendLine($"      return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
        sb.AppendLine("    }");
        sb.AppendLine();
      }
    }
  }

  private static void EmitNoMatch(StringBuilder sb)
  {
    sb.AppendLine("    // No route matched. A command that matched apart from an undeclared option names that option.");
    sb.AppendLine("    if (__unknownOption is not null)");
    sb.AppendLine("    {");
    sb.AppendLine("      await app.Terminal.WriteErrorLineAsync(global::TimeWarp.Nuru.NuruUnknownOption.FormatMessage(__unknownOption, __unknownOptionForms)).ConfigureAwait(false);");
    sb.AppendLine("      return 1;");
    sb.AppendLine("    }");
    sb.AppendLine();
    sb.AppendLine("    await app.Terminal.WriteErrorLineAsync(\"Unknown command. Use --help for usage.\").ConfigureAwait(false);");
    sb.AppendLine("    return 1;");
  }
}
