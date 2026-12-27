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
  private static void EmitBuiltInFlags(StringBuilder stringBuilder, AppModel appModel, string methodSuffix)
  {
    if (appModel.HasHelp)
    {
      stringBuilder.AppendLine("    // Built-in: --help");
      stringBuilder.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.HelpForms.Select(f => $"\"{f}\""))}])");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine($"      PrintHelp{methodSuffix}(app.Terminal);");
      stringBuilder.AppendLine("      return 0;");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine("    // Built-in: --version");
    stringBuilder.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.VersionForms.Select(f => $"\"{f}\""))}])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      PrintVersion(app.Terminal);");
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    string nameLiteral = appModel.Name is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(appModel.Name)}\"" : "null";
    stringBuilder.AppendLine("    // Built-in: --capabilities --search <query> --group-filter <group>");
    stringBuilder.AppendLine("    if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\") && (routeArgs[3] == \"--group-filter\" || routeArgs[3] == \"-g\"))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.CapabilitySearch.SearchAsync(app.Terminal, {nameLiteral}, query: routeArgs[2], groupFilter: routeArgs[4]).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --capabilities --group-filter <group> --search <query>");
    stringBuilder.AppendLine("    if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\") && (routeArgs[3] == \"--search\" || routeArgs[3] == \"-s\"))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.CapabilitySearch.SearchAsync(app.Terminal, {nameLiteral}, query: routeArgs[4], groupFilter: routeArgs[2]).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --capabilities --search <query>");
    stringBuilder.AppendLine("    if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\"))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.CapabilitySearch.SearchAsync(app.Terminal, {nameLiteral}, query: routeArgs[2]).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --capabilities with --group-filter (for AI tools)");
    stringBuilder.AppendLine("    if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\"))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      PrintCapabilities{methodSuffix}(app.Terminal, groupFilter: routeArgs[2]);");
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --capabilities (for AI tools)");
    stringBuilder.AppendLine($"    if (routeArgs is [{string.Join(" or ", BuiltInFlags.CapabilitiesForms.Select(f => $"\"{f}\""))}])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      PrintCapabilities{methodSuffix}(app.Terminal);");
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    if (appModel.HasCheckUpdatesRoute)
    {
      stringBuilder.AppendLine("    // Built-in: --check-updates (opt-in via AddCheckUpdatesRoute())");
      stringBuilder.AppendLine("    if (routeArgs is [\"--check-updates\"])");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine("      await global::TimeWarp.Nuru.UpdateChecker.CheckForUpdatesAsync(app.Terminal).ConfigureAwait(false);");
      stringBuilder.AppendLine("      return 0;");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
    }

    if (appModel.McpRouteModel is McpRouteModel mcpRouteModel)
    {
      EmitMcpRoute(stringBuilder, mcpRouteModel);
    }

    if (appModel.ServeRouteModel is not null)
    {
      EmitServeRoute(stringBuilder, methodSuffix);
    }

    if (appModel.HasCompletion)
    {
      EmitCompletionRoutes(stringBuilder, methodSuffix);
    }
  }

  private static void EmitMcpRoute(StringBuilder stringBuilder, McpRouteModel mcpRouteModel)
  {
    string instructions = mcpRouteModel.Instructions is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(mcpRouteModel.Instructions)}\"";
    string groupFilter = mcpRouteModel.GroupFilter is null
      ? "null"
      : $"\"{EmitterStringUtils.EscapeForStringLiteral(mcpRouteModel.GroupFilter)}\"";

    stringBuilder.AppendLine("    // Built-in: mcp (opt-in via AddMcpRoute())");
    stringBuilder.AppendLine($"    if (routeArgs is [\"{BuiltInFlags.McpRouteForm}\"])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      global::TimeWarp.Nuru.McpHost.NuruMcpHostOptions __mcpOptions = new()");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        Instructions = {instructions},");
    stringBuilder.AppendLine($"        GroupFilter = {groupFilter},");
    stringBuilder.AppendLine($"        NuruMcpContentFormat = (global::TimeWarp.Nuru.McpHost.NuruMcpContentFormat){mcpRouteModel.ContentFormat.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    stringBuilder.AppendLine("      };");
    stringBuilder.AppendLine("      return await global::TimeWarp.Nuru.McpHost.NuruMcpServer.RunStdioAsync(app, __mcpOptions, cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }

  private static void EmitServeRoute(StringBuilder stringBuilder, string methodSuffix)
  {
    string form = BuiltInFlags.ServeRouteForm;
    stringBuilder.AppendLine("    // Built-in: serve, serve --status, serve --stop (opt-in via AddServeRoute())");
    stringBuilder.AppendLine($"    if (routeArgs is [\"{form}\"])");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.RunAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine($"    if (routeArgs is [\"{form}\", \"--status\"])");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.StatusAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine($"    if (routeArgs is [\"{form}\", \"--stop\"])");
    stringBuilder.AppendLine($"      return await global::TimeWarp.Nuru.Daemon.NuruDaemonServer.StopAsync(app, __DaemonOptions{methodSuffix}(), cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine();
  }

  private static void EmitCompletionRoutes(StringBuilder stringBuilder, string methodSuffix)
  {
    stringBuilder.AppendLine("    // Built-in: __complete (shell completion callback)");
    stringBuilder.AppendLine("    if (routeArgs.Length >= 2 && routeArgs[0] == \"__complete\" && int.TryParse(routeArgs[1], out int completionIndex))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string[] completionWords = routeArgs.Length > 2 ? routeArgs[2..] : [];");
    stringBuilder.AppendLine("      var completionContext = new global::TimeWarp.Nuru.CompletionContext(completionWords, completionIndex);");
    stringBuilder.AppendLine("      return global::TimeWarp.Nuru.DynamicCompletionHandler.HandleCompletion(completionContext, app.CompletionSourceRegistry, app.ShellCompletionProvider ?? global::TimeWarp.Nuru.EmptyShellCompletionProvider.SharedEmptyShellCompletionProvider, app.Terminal);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --generate-completion (generates shell script)");
    stringBuilder.AppendLine("    if (routeArgs is [\"--generate-completion\", var genShell])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    stringBuilder.AppendLine("      string script = genShell.ToLowerInvariant() switch");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        \"bash\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateBash(appName),");
    stringBuilder.AppendLine("        \"zsh\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateZsh(appName),");
    stringBuilder.AppendLine("        \"fish\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GenerateFish(appName),");
    stringBuilder.AppendLine("        \"pwsh\" or \"powershell\" => global::TimeWarp.Nuru.DynamicCompletionScriptGenerator.GeneratePowerShell(appName),");
    stringBuilder.AppendLine("        _ => throw new global::System.ArgumentException($\"Unknown shell: {genShell}. Supported: bash, zsh, fish, pwsh\")");
    stringBuilder.AppendLine("      };");
    stringBuilder.AppendLine("      await app.Terminal.WriteLineAsync(script).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return 0;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --install-completion --dry-run (preview installation)");
    stringBuilder.AppendLine("    if (routeArgs is [\"--install-completion\", \"--dry-run\"])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    stringBuilder.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, null, dryRun: true);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    if (routeArgs is [\"--install-completion\", \"--dry-run\", var dryRunShell])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    stringBuilder.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, dryRunShell, dryRun: true);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // Built-in: --install-completion (installs shell script)");
    stringBuilder.AppendLine("    if (routeArgs is [\"--install-completion\"])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    stringBuilder.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, null, dryRun: false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    if (routeArgs is [\"--install-completion\", var installShell])");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string appName = global::System.IO.Path.GetFileNameWithoutExtension(global::System.Environment.ProcessPath ?? \"app\");");
    stringBuilder.AppendLine("      return global::TimeWarp.Nuru.InstallCompletionHandler.Install(app.Terminal, appName, installShell, dryRun: false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }

  private static void EmitInteractiveFlag(StringBuilder stringBuilder, AppModel appModel, string methodSuffix)
  {
    if (appModel.HasRepl)
    {
      bool autoStartWhenEmpty = appModel.OptionsReplModel?.AutoStartWhenEmpty ?? false;

      stringBuilder.AppendLine("    // Built-in: --interactive / -i (REPL mode, opt-in via AddRepl())");
      stringBuilder.AppendLine("    // Emitted BEFORE user routes so catch-all routes don't intercept it");
      stringBuilder.AppendLine("    if (routeArgs is [\"--interactive\"] or [\"-i\"])");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine($"      return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();

      if (autoStartWhenEmpty)
      {
        stringBuilder.AppendLine("    // Auto-start REPL when no arguments provided (AutoStartWhenEmpty = true)");
        stringBuilder.AppendLine("    if (routeArgs.Length == 0)");
        stringBuilder.AppendLine("    {");
        stringBuilder.AppendLine($"      return await RunReplAsync{methodSuffix}(app, cancellationToken).ConfigureAwait(false);");
        stringBuilder.AppendLine("    }");
        stringBuilder.AppendLine();
      }
    }
  }

  private static void EmitNoMatch(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine("    // No route matched. A command that matched apart from an undeclared option names that option.");
    stringBuilder.AppendLine("    if (__unknownOption is not null)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await app.Terminal.WriteErrorLineAsync(global::TimeWarp.Nuru.NuruUnknownOption.FormatMessage(__unknownOption, __unknownOptionForms)).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return 1;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    await app.Terminal.WriteErrorLineAsync(\"Unknown command. Use --help for usage.\").ConfigureAwait(false);");
    stringBuilder.AppendLine("    return 1;");
  }
}
