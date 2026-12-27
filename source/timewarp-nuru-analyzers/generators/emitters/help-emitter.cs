#region Purpose
// Emits help text generation code from route definitions.
// Generates the PrintHelp method for --help flag handling.
#endregion

#region Design
// A root default route has no command literal, so per-route help never runs for it
// (RouteHelpEmitter skips a route whose literal prefix is empty). Root help prints that
// route's description, Details, parameters, options, and examples and omits the
// blank command row. A description-only default route stays under Commands, which is the
// only place its description is shown. A named command stays a command row; its parameters
// stay on that command's help page.
// - A default route with parameters, options, examples, or Details is promoted to the root page, and the usage line
//   adds its pattern, concatenated rather than interpolated because parameter braces are not format holes.
// - A command row shows the command name only (group prefix pattern, else the first literal), falling back to
//   FullPattern when no literal exists. Routes are grouped by GroupPrefix, and a [NuruRouteGroup(Description
//   = ...)] prints under its group heading.
// - The Options table is separated from the first command heading.
// - Command tables (root lists and REPL) take their Command and Description columns from
//   HelpCommandTableColumns, the sizing policy shared with group-level help (task 627).
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class HelpEmitter
{
  private const string PerCommandHelpDescription = "Show help for this command";

  private static readonly (string Command, string Description)[] ReplCommandRows =
  [
    ("exit", "Exit the REPL"),
    ("quit", "Exit the REPL"),
    ("q", "Exit the REPL"),
    ("clear", "Clear the screen"),
    ("cls", "Clear the screen"),
    ("clear-history", "Clear command history"),
    ("history", "Show command history"),
    ("key-bindings", "Show REPL key bindings"),
    ("help", "Show REPL help")
  ];

  public static void Emit(StringBuilder stringBuilder, AppModel appModel, string methodSuffix = "")
  {
    stringBuilder.AppendLine($"  private static void PrintHelp{methodSuffix}(ITerminal terminal)");
    stringBuilder.AppendLine("  {");

    stringBuilder.AppendLine("    // Get app name: explicit > assembly name > \"app\"");
    if (appModel.Name is not null)
    {
      stringBuilder.AppendLine($"    string __appName = \"{EmitterStringUtils.EscapeForStringLiteral(appModel.Name)}\";");
    }
    else
    {
      stringBuilder.AppendLine("    string __appName = global::System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? \"app\";");
    }

    HelpModel optionsHelpModel = appModel.OptionsHelpModel ?? HelpModel.DefaultHelpModel;
    List<RouteDefinition> visibleRoutes = [.. appModel.RoutesEquatableArray.Where(routeDefinition => ShouldListRoute(routeDefinition, optionsHelpModel))];
    List<RouteDefinition> promotedRoutes = [.. visibleRoutes.Where(IsPromotedRootDefault)];
    bool hasOtherCommands = visibleRoutes.Count > promotedRoutes.Count;

    EmitHeader(stringBuilder, appModel);
    EmitUsage(stringBuilder, promotedRoutes, hasOtherCommands);
    EmitPromotedDescriptions(stringBuilder, promotedRoutes);
    EmitParameters(stringBuilder, [.. promotedRoutes.SelectMany(routeDefinition => routeDefinition.Parameters)], "    ", root: true);
    EmitOptions(stringBuilder, [.. promotedRoutes.SelectMany(routeDefinition => routeDefinition.Options)], "    ", appModel);
    EmitPromotedExamples(stringBuilder, promotedRoutes);
    EmitCommands(stringBuilder, appModel, visibleRoutes);

    stringBuilder.AppendLine("  }");
  }

  private static void EmitHeader(StringBuilder stringBuilder, AppModel appModel)
  {
    string version = appModel.Version ?? "1.0.0";
    stringBuilder.AppendLine("    terminal.WriteLine(\"Version:\".BrightCyan().Bold());");
    stringBuilder.AppendLine($"    terminal.WriteLine(\"  v{EmitterStringUtils.EscapeForStringLiteral(version)}\".BrightCyan().Bold());");
    stringBuilder.AppendLine("    terminal.WriteLine();");

    if (appModel.Description is not null)
    {
      stringBuilder.AppendLine("    terminal.WriteLine(\"Description:\");");
      stringBuilder.AppendLine($"    terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(appModel.Description)}\");");
    }

    stringBuilder.AppendLine("    terminal.WriteLine();");
  }

  private static void EmitUsage(StringBuilder stringBuilder, List<RouteDefinition> promotedRoutes, bool hasOtherCommands)
  {
    stringBuilder.AppendLine("    terminal.WriteLine(\"Usage:\".Yellow());");
    foreach (RouteDefinition routeDefinition in promotedRoutes)
    {
      string pattern = HelpPatternHelper.BuildPatternDisplay(routeDefinition);
      if (pattern.Length == 0)
      {
        continue;
      }

      string escaped = EmitterStringUtils.EscapeForStringLiteral(pattern);
      stringBuilder.AppendLine($"    terminal.WriteLine((\"  \" + __appName + \" {escaped}\").Yellow());");
    }

    if (promotedRoutes.Count == 0 || hasOtherCommands)
    {
      stringBuilder.AppendLine("    terminal.WriteLine($\"  {__appName} [command] [options]\".Yellow());");
    }
    else
    {
      stringBuilder.AppendLine("    terminal.WriteLine($\"  {__appName} [options]\".Yellow());");
    }

    stringBuilder.AppendLine("    terminal.WriteLine();");
  }

  private static void EmitCommands(StringBuilder stringBuilder, AppModel appModel, List<RouteDefinition> visibleRoutes)
  {
    HelpModel optionsHelpModel = appModel.OptionsHelpModel ?? HelpModel.DefaultHelpModel;
    List<RouteDefinition> commandRoutes = [.. visibleRoutes.Where(routeDefinition => !IsPromotedRootDefault(routeDefinition))];

    bool hasUserCommands = commandRoutes.Count > 0;
    bool showReplCommands = optionsHelpModel.ShowReplCommandsInCli && appModel.HasRepl;
    if (!hasUserCommands && !showReplCommands)
    {
      return;
    }

    stringBuilder.AppendLine("    terminal.WriteLine();");

    IEnumerable<IGrouping<string, RouteDefinition>> groups = commandRoutes
      .GroupBy(routeDefinition => routeDefinition.GroupPrefix ?? "")
      .OrderBy(eachGrouping => eachGrouping.Key);

    bool firstGroup = true;
    foreach (IGrouping<string, RouteDefinition> grouping in groups)
    {
      string categoryName = string.IsNullOrEmpty(grouping.Key)
        ? "Commands"
        : grouping.Key;

      if (!firstGroup)
      {
        stringBuilder.AppendLine("    terminal.WriteLine();");
      }

      stringBuilder.AppendLine($"    terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(categoryName)}:\".Cyan().Bold());");

      string? groupDescription = string.IsNullOrEmpty(grouping.Key)
        ? null
        : grouping.Select(eachRouteDefinition => eachRouteDefinition.FindGroupDescription(grouping.Key)).FirstOrDefault(description => description is not null);
      if (groupDescription is not null)
      {
        stringBuilder.AppendLine($"    terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(groupDescription)}\");");
      }

      List<string> descriptions = [.. grouping.Select(eachRouteDefinition => eachRouteDefinition.Description ?? "")];
      if (optionsHelpModel.ShowPerCommandHelpRoutes)
      {
        descriptions.Add(PerCommandHelpDescription);
      }

      stringBuilder.AppendLine("    terminal.WriteTable(table => table");
      HelpCommandTableColumns.Emit(stringBuilder, "      ", "terminal", descriptions);

      foreach (RouteDefinition routeDefinition in grouping)
      {
        string commandName = GetCommandName(routeDefinition);
        string description = routeDefinition.Description ?? "";
        stringBuilder.AppendLine($"      .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(commandName)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");

        if (optionsHelpModel.ShowPerCommandHelpRoutes)
        {
          stringBuilder.AppendLine($"      .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(commandName)} --help\", \"{PerCommandHelpDescription}\")");
        }
      }

      stringBuilder.AppendLine("      .HideHeaders()         // ← Remove headers");
      stringBuilder.AppendLine("    );");
      firstGroup = false;
    }

    if (showReplCommands)
    {
      if (!firstGroup)
      {
        stringBuilder.AppendLine("    terminal.WriteLine();");
      }

      stringBuilder.AppendLine("    terminal.WriteLine(\"REPL:\".Cyan().Bold());");
      stringBuilder.AppendLine("    terminal.WriteTable(table => table");
      HelpCommandTableColumns.Emit(stringBuilder, "      ", "terminal", ReplCommandRows.Select(row => row.Description));
      foreach ((string command, string description) in ReplCommandRows)
      {
        stringBuilder.AppendLine($"      .AddRow(\"{command}\", \"{description}\")");
      }

      stringBuilder.AppendLine("      .HideHeaders()");
      stringBuilder.AppendLine("    );");
    }
  }

  private static string GetCommandName(RouteDefinition routeDefinition)
  {
    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      return routeDefinition.FullPattern;
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (segmentDefinition is LiteralDefinition literalDefinition)
      {
        return literalDefinition.Value;
      }
    }

    return routeDefinition.FullPattern;
  }

  private static bool IsRootDefaultRoute(RouteDefinition routeDefinition)
  {
    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      return false;
    }

    return string.IsNullOrWhiteSpace(GetCommandName(routeDefinition));
  }

  private static bool IsPromotedRootDefault(RouteDefinition routeDefinition)
  {
    if (!IsRootDefaultRoute(routeDefinition))
    {
      return false;
    }

    return routeDefinition.Parameters.Any() || routeDefinition.Options.Any() || routeDefinition.HasExamples || routeDefinition.Details is not null;
  }

  private static void EmitPromotedDescriptions(StringBuilder stringBuilder, List<RouteDefinition> promotedRoutes)
  {
    bool wroteDescription = false;
    foreach (RouteDefinition routeDefinition in promotedRoutes)
    {
      if (!string.IsNullOrEmpty(routeDefinition.Description))
      {
        stringBuilder.AppendLine($"    terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Description)}\");");
        wroteDescription = true;
      }

      if (routeDefinition.Details is not null)
      {
        if (wroteDescription)
          stringBuilder.AppendLine("    terminal.WriteLine();");
        stringBuilder.AppendLine($"    terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Details)}\");");
        wroteDescription = true;
      }
    }

    if (wroteDescription)
    {
      stringBuilder.AppendLine("    terminal.WriteLine();");
    }
  }

  internal static void EmitParameters(StringBuilder stringBuilder, List<ParameterDefinition> parameters, string indent, bool root)
  {
    if (parameters.Count == 0)
    {
      return;
    }

    bool anyDescriptions = parameters.Any(eachParameterDefinition => !string.IsNullOrEmpty(eachParameterDefinition.Description));

    EmitTableStart(stringBuilder, indent, root, "Parameters");
    stringBuilder.AppendLine($"{indent}  .AddKeyColumn(\"Name\")");
    stringBuilder.AppendLine($"{indent}  .AddKeyColumn(\"Required\")");
    stringBuilder.AppendLine($"{indent}  .AddKeyColumn(\"Type\")");
    if (anyDescriptions)
    {
      stringBuilder.AppendLine($"{indent}  .AddTextColumn(\"Description\")");
    }

    foreach (ParameterDefinition parameterDefinition in parameters)
    {
      string name;
      if (parameterDefinition.IsRaw)
        name = $"**{parameterDefinition.Name}";
      else if (parameterDefinition.IsCatchAll)
        name = $"*{parameterDefinition.Name}";
      else
        name = parameterDefinition.Name;

      string required = parameterDefinition.IsOptional ? "No" : "Yes";
      string type;
      if (parameterDefinition.IsRaw && !parameterDefinition.HasTypeConstraint)
        type = "string[]";
      else if (parameterDefinition.HasTypeConstraint && parameterDefinition.TypeConstraint is not null)
        type = parameterDefinition.TypeConstraint;
      else
        type = "string";

      if (anyDescriptions)
      {
        string description = parameterDefinition.Description ?? "";
        stringBuilder.AppendLine($"{indent}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
      }
      else
      {
        stringBuilder.AppendLine($"{indent}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\")");
      }
    }

    stringBuilder.AppendLine($"{indent});");
    if (root)
      stringBuilder.AppendLine("    terminal.WriteLine();");
  }

  private static void EmitPromotedExamples(StringBuilder stringBuilder, List<RouteDefinition> promotedRoutes)
  {
    bool anyExamples = promotedRoutes.Any(eachRouteDefinition => eachRouteDefinition.HasExamples);
    if (!anyExamples)
    {
      return;
    }

    stringBuilder.AppendLine("    terminal.WriteLine();");
    stringBuilder.AppendLine("    terminal.WriteLine(\"Examples:\".Cyan().Bold());");
    foreach (RouteDefinition routeDefinition in promotedRoutes)
    {
      if (!routeDefinition.HasExamples)
      {
        continue;
      }

      foreach (ExampleDefinition exampleDefinition in routeDefinition.ExamplesEquatableArray)
      {
        stringBuilder.AppendLine($"    terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Command)}\");");
        if (!string.IsNullOrEmpty(exampleDefinition.Description))
        {
          stringBuilder.AppendLine($"    terminal.WriteLine(\"    \" + \"{EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Description)}\".Dim());");
        }
      }
    }
  }

  private static string FormatOptionDisplay(OptionDefinition optionDefinition)
  {
    string optionDisplay = (optionDefinition.LongForm, optionDefinition.ShortForm) switch
    {
      (not null, not null) => $"--{optionDefinition.LongForm}, -{optionDefinition.ShortForm}",
      (not null, null) => $"--{optionDefinition.LongForm}",
      (null, not null) => $"-{optionDefinition.ShortForm}",
      _ => "[invalid]"
    };

    if (!optionDefinition.ExpectsValue)
    {
      return optionDisplay;
    }

    string valueName = optionDefinition.ParameterName ?? "value";
    return optionDefinition.ParameterIsOptional
      ? $"{optionDisplay} [{valueName}]"
      : $"{optionDisplay} <{valueName}>";
  }

  private static void EmitTableStart(StringBuilder stringBuilder, string indent, bool root, string title)
  {
    string terminal = root ? "terminal" : "app.Terminal";
    if (!root)
      stringBuilder.AppendLine($"{indent}{terminal}.WriteLine();");

    string style = root ? ".Cyan().Bold()" : "";
    stringBuilder.AppendLine($"{indent}{terminal}.WriteLine(\"{title}:\"{style});");
    stringBuilder.AppendLine($"{indent}{terminal}.WriteTable(table => table");
  }

  internal static void EmitOptions(StringBuilder stringBuilder, List<OptionDefinition> options, string indent, AppModel? rootAppModel = null)
  {
    if (options.Count == 0 && rootAppModel is null)
      return;

    EmitTableStart(stringBuilder, indent, rootAppModel is not null, "Options");
    stringBuilder.AppendLine($"{indent}  .AddKeyColumn(\"Option\")");
    stringBuilder.AppendLine($"{indent}  .AddTextColumn(\"Description\")");
    foreach (OptionDefinition optionDefinition in options)
    {
      string optionDisplay = FormatOptionDisplay(optionDefinition);
      string description = optionDefinition.Description ?? (optionDefinition.IsOptional ? "(optional)" : "");
      stringBuilder.AppendLine($"{indent}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(optionDisplay)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
    }

    if (rootAppModel is not null)
      EmitBuiltInOptions(stringBuilder, rootAppModel);

    stringBuilder.AppendLine($"{indent});");
  }

  private static void EmitBuiltInOptions(StringBuilder stringBuilder, AppModel appModel)
  {
    HelpModel optionsHelpModel = appModel.OptionsHelpModel ?? HelpModel.DefaultHelpModel;
    stringBuilder.AppendLine("      .AddRow(\"--help, -h\", \"Show this help message\")");
    stringBuilder.AppendLine("      .AddRow(\"--version\", \"Show version information\")");
    stringBuilder.AppendLine("      .AddRow(\"--capabilities\", \"Show capabilities for AI tools\")");
    stringBuilder.AppendLine("      .AddRow(\"--capabilities --group-filter <group>\", \"Filter capabilities by group prefix\")");
    stringBuilder.AppendLine("      .AddRow(\"--capabilities --search <query>\", \"Search capabilities using nuru\")");
    stringBuilder.AppendLine("      .AddRow(\"--json-args <value>\", \"Bind arguments from -, @path, or an inline JSON object\")");
    if (appModel.McpRouteModel is not null)
    {
      stringBuilder.AppendLine($"      .AddRow(\"{BuiltInFlags.McpRouteForm}\", \"Serve the routes as MCP tools over stdio\")");
    }

    if (appModel.ServeRouteModel is not null)
    {
      stringBuilder.AppendLine($"      .AddRow(\"{BuiltInFlags.ServeRouteForm}\", \"Serve the routes from a local server that later calls forward to\")");
      stringBuilder.AppendLine($"      .AddRow(\"{BuiltInFlags.ServeRouteForm} --status | --stop\", \"Report or stop the running server\")");
      stringBuilder.AppendLine("      .AddRow(\"--daemon | --no-daemon\", \"Forward this call to the server (starting it) or run it here\")");
    }

    if (optionsHelpModel.ShowCompletionRoutes && appModel.HasCompletion)
    {
      stringBuilder.AppendLine("      .AddRow(\"__complete\", \"Shell completion callback\")");
      stringBuilder.AppendLine("      .AddRow(\"--generate-completion\", \"Generate a shell completion script\")");
      stringBuilder.AppendLine("      .AddRow(\"--install-completion\", \"Install shell completion\")");
    }

    stringBuilder.AppendLine("      .HideHeaders()         // ← Remove headers");
  }

  private static bool ShouldListRoute(RouteDefinition routeDefinition, HelpModel optionsHelpModel)
  {
    if (!optionsHelpModel.ShowPerCommandHelpRoutes && IsPerCommandHelpRoute(routeDefinition))
    {
      return false;
    }

    string commandName = GetCommandName(routeDefinition);
    foreach (string pattern in optionsHelpModel.ExcludePatternsEquatableArray)
    {
      if (MatchesWildcard(commandName, pattern) || MatchesWildcard(routeDefinition.FullPattern, pattern) || MatchesWildcard(routeDefinition.OriginalPattern, pattern))
      {
        return false;
      }
    }

    return true;
  }

  private static bool IsPerCommandHelpRoute(RouteDefinition routeDefinition)
  {
    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (segmentDefinition is OptionDefinition optionDefinition
        && !optionDefinition.ExpectsValue
        && optionDefinition.LongForm is "help")
      {
        return true;
      }
    }

    return false;
  }

  private static bool MatchesWildcard(string value, string pattern)
  {
    if (string.IsNullOrEmpty(pattern))
    {
      return false;
    }

    string regex = "^" + Regex.Escape(pattern).Replace("\\*", ".*", StringComparison.Ordinal) + "$";
    return Regex.IsMatch(value, regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
  }

}
