#region Purpose
// Emits REPL (Read-Eval-Print Loop) support code.
// Generates the GeneratedReplRouteProvider class and RunReplAsync method.
#endregion

#region Design
// - RunReplAsync calls ExecuteRouteAsync directly, the same route matching core RunAsync uses.
// - It forwards the session's per-command linked token so Ctrl+C cancels the running command.
// - Enum completions are position-aware: values are offered only at the parameter's position after its
//   command prefix.
// - Route option completions are scoped to the matched command; global options are offered only while typing
//   `-` or `--`.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, ImmutableArray<RouteDefinition> endpoints, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // REPL (INTERACTIVE MODE) SUPPORT");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();

    EmitGeneratedReplRouteProvider(stringBuilder, appModel, methodSuffix, endpoints, enumValues);
    stringBuilder.AppendLine();
    EmitRunReplAsyncMethod(stringBuilder, appModel, methodSuffix);
  }

  private static void EmitGeneratedReplRouteProvider(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, ImmutableArray<RouteDefinition> endpoints, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    IEnumerable<RouteDefinition> allRoutes = appModel.RoutesEquatableArray.Concat(endpoints);

    List<string> commandPrefixes = CompletionDataExtractor.ExtractCommandPrefixes(allRoutes);
    List<CompletionDataExtractor.OptionInfo> options = CompletionDataExtractor.ExtractOptions(allRoutes);
    List<CompletionDataExtractor.RouteOptionInfo> routeOptions = CompletionDataExtractor.ExtractRouteOptions(allRoutes);
    List<CompletionDataExtractor.ParameterInfo> parameters = CompletionDataExtractor.ExtractParameters(allRoutes);
    List<CompletionDataExtractor.EnumParameterInfo> enumParameters = CompletionDataExtractor.ExtractEnumParameters(allRoutes, enumValues);

    string className = $"GeneratedReplRouteProvider{methodSuffix}";

    stringBuilder.AppendLine($"  private sealed class {className} : global::TimeWarp.Nuru.IReplRouteProvider");
    stringBuilder.AppendLine("  {");

    stringBuilder.AppendLine("    private static readonly string[] CommandPrefixes =");
    stringBuilder.AppendLine("    [");
    foreach (string prefix in commandPrefixes.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
    {
      stringBuilder.AppendLine($"      \"{EmitterStringUtils.EscapeForStringLiteral(prefix)}\",");
    }

    stringBuilder.AppendLine("    ];");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    public global::System.Collections.Generic.IReadOnlyList<string> GetCommandPrefixes() => CommandPrefixes;");
    stringBuilder.AppendLine();

    EmitGetCompletionsMethod(stringBuilder, commandPrefixes, options, routeOptions, parameters, enumParameters);

    stringBuilder.AppendLine("    public bool IsKnownCommand(string token)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      if (string.IsNullOrEmpty(token))");
    stringBuilder.AppendLine("        return false;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      foreach (string prefix in CommandPrefixes)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        if (string.Equals(prefix, token, global::System.StringComparison.OrdinalIgnoreCase))");
    stringBuilder.AppendLine("          return true;");
    stringBuilder.AppendLine("        if (prefix.StartsWith(token + \" \", global::System.StringComparison.OrdinalIgnoreCase))");
    stringBuilder.AppendLine("          return true;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return false;");
    stringBuilder.AppendLine("    }");

    stringBuilder.AppendLine("  }");
  }

  private static void EmitGetCompletionsMethod(StringBuilder stringBuilder, List<string> commandPrefixes, List<CompletionDataExtractor.OptionInfo> options, List<CompletionDataExtractor.RouteOptionInfo> routeOptions, List<CompletionDataExtractor.ParameterInfo> parameters, List<CompletionDataExtractor.EnumParameterInfo> enumParameters)
  {
    stringBuilder.AppendLine("    public global::System.Collections.Generic.IEnumerable<global::TimeWarp.Nuru.CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      // Determine current input context");
    stringBuilder.AppendLine("      string currentInput = args.Length > 0 && !hasTrailingSpace ? args[^1] : \"\";");
    stringBuilder.AppendLine("      string prefix = args.Length > 0 ? string.Join(\" \", hasTrailingSpace ? args : args[..^1]) : \"\";");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      // Track yielded completions to prevent duplicates");
    stringBuilder.AppendLine("      global::System.Collections.Generic.HashSet<string> yielded = new(global::System.StringComparer.OrdinalIgnoreCase);");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("      // Command prefix completions");
    stringBuilder.AppendLine("      foreach (string cmd in CommandPrefixes)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        // If we have a prefix, check if this command starts with prefix + space");
    stringBuilder.AppendLine("        if (!string.IsNullOrEmpty(prefix))");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          string prefixWithSpace = prefix + \" \";");
    stringBuilder.AppendLine("          if (cmd.StartsWith(prefixWithSpace, global::System.StringComparison.OrdinalIgnoreCase))");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            string nextWord = cmd[prefixWithSpace.Length..];");
    stringBuilder.AppendLine("            int spaceIdx = nextWord.IndexOf(' ');");
    stringBuilder.AppendLine("            if (spaceIdx >= 0) nextWord = nextWord[..spaceIdx];");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("            if (nextWord.StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase) && yielded.Add(nextWord))");
    stringBuilder.AppendLine("            {");
    stringBuilder.AppendLine("              yield return new global::TimeWarp.Nuru.CompletionCandidate(nextWord, null, global::TimeWarp.Nuru.CompletionType.Command);");
    stringBuilder.AppendLine("            }");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("        else if (args.Length <= 1)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          // At the start - suggest first word of commands");
    stringBuilder.AppendLine("          string firstWord = cmd;");
    stringBuilder.AppendLine("          int spaceIdx = cmd.IndexOf(' ');");
    stringBuilder.AppendLine("          if (spaceIdx >= 0) firstWord = cmd[..spaceIdx];");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("          if (firstWord.StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase) && yielded.Add(firstWord))");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            yield return new global::TimeWarp.Nuru.CompletionCandidate(firstWord, null, global::TimeWarp.Nuru.CompletionType.Command);");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("      // --help is always available");
    stringBuilder.AppendLine("      if ((string.IsNullOrEmpty(currentInput) || \"--help\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase)) && yielded.Add(\"--help\"))");
    stringBuilder.AppendLine("        yield return new global::TimeWarp.Nuru.CompletionCandidate(\"--help\", \"Show help for this command\", global::TimeWarp.Nuru.CompletionType.Option);");
    stringBuilder.AppendLine();

    if (enumParameters.Count > 0)
    {
      stringBuilder.AppendLine("      // Enum parameter completions (position-aware)");
      foreach (CompletionDataExtractor.EnumParameterInfo enumParameterInfo in enumParameters)
      {
        int cmdWordCount = enumParameterInfo.CommandPrefix.Split(' ').Length;
        stringBuilder.AppendLine($"      // Enum completions for '{EmitterStringUtils.EscapeForStringLiteral(enumParameterInfo.CommandPrefix)}' parameter '{enumParameterInfo.ParameterName}' at position {enumParameterInfo.Position}");
        stringBuilder.AppendLine($"      if (string.Equals(prefix, \"{EmitterStringUtils.EscapeForStringLiteral(enumParameterInfo.CommandPrefix)}\", global::System.StringComparison.OrdinalIgnoreCase) ||");
        stringBuilder.AppendLine($"          prefix.StartsWith(\"{EmitterStringUtils.EscapeForStringLiteral(enumParameterInfo.CommandPrefix)} \", global::System.StringComparison.OrdinalIgnoreCase))");
        stringBuilder.AppendLine("      {");
        stringBuilder.AppendLine($"        int paramPos = args.Length - (hasTrailingSpace ? 0 : 1) - {cmdWordCount};");
        stringBuilder.AppendLine($"        if (paramPos == {enumParameterInfo.Position})");
        stringBuilder.AppendLine("        {");
        foreach (string value in enumParameterInfo.Values)
        {
          stringBuilder.AppendLine($"          if (\"{value}\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase) && yielded.Add(\"{value}\"))");
          stringBuilder.AppendLine($"            yield return new global::TimeWarp.Nuru.CompletionCandidate(\"{value}\", null, global::TimeWarp.Nuru.CompletionType.Enum);");
        }

        stringBuilder.AppendLine("        }");
        stringBuilder.AppendLine("      }");
      }

      stringBuilder.AppendLine();
    }

    if (routeOptions.Count > 0)
    {
      stringBuilder.AppendLine("      // Context-aware route option completions");
      foreach (CompletionDataExtractor.RouteOptionInfo routeOptionInfo in routeOptions)
      {
        stringBuilder.AppendLine($"      // Options for '{EmitterStringUtils.EscapeForStringLiteral(routeOptionInfo.CommandPrefix)}'");
        stringBuilder.AppendLine($"      if (string.Equals(prefix, \"{EmitterStringUtils.EscapeForStringLiteral(routeOptionInfo.CommandPrefix)}\", global::System.StringComparison.OrdinalIgnoreCase) ||");
        stringBuilder.AppendLine($"          prefix.StartsWith(\"{EmitterStringUtils.EscapeForStringLiteral(routeOptionInfo.CommandPrefix)} \", global::System.StringComparison.OrdinalIgnoreCase))");
        stringBuilder.AppendLine("      {");
        foreach (CompletionDataExtractor.OptionInfo optionInfo in routeOptionInfo.Options)
        {
          if (optionInfo.LongForm is not null)
          {
            string description = optionInfo.Description is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(optionInfo.Description)}\"" : "null";
            stringBuilder.AppendLine($"        if ((string.IsNullOrEmpty(currentInput) || \"--{optionInfo.LongForm}\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase)) && yielded.Add(\"--{optionInfo.LongForm}\"))");
            stringBuilder.AppendLine($"          yield return new global::TimeWarp.Nuru.CompletionCandidate(\"--{optionInfo.LongForm}\", {description}, global::TimeWarp.Nuru.CompletionType.Option);");
          }

          if (optionInfo.ShortForm is not null)
          {
            string description = optionInfo.Description is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(optionInfo.Description)}\"" : "null";
            stringBuilder.AppendLine($"        if ((string.IsNullOrEmpty(currentInput) || \"-{optionInfo.ShortForm}\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase)) && yielded.Add(\"-{optionInfo.ShortForm}\"))");
            stringBuilder.AppendLine($"          yield return new global::TimeWarp.Nuru.CompletionCandidate(\"-{optionInfo.ShortForm}\", {description}, global::TimeWarp.Nuru.CompletionType.Option);");
          }
        }

        stringBuilder.AppendLine("      }");
      }

      stringBuilder.AppendLine();
    }

    if (options.Count > 0)
    {
      stringBuilder.AppendLine("      // Global option completions (when typing - or --)");
      stringBuilder.AppendLine("      if (currentInput.StartsWith(\"-\", global::System.StringComparison.Ordinal))");
      stringBuilder.AppendLine("      {");

      foreach (CompletionDataExtractor.OptionInfo optionInfo in options.DistinctBy(eachOptionInfo => eachOptionInfo.LongForm ?? eachOptionInfo.ShortForm))
      {
        if (optionInfo.LongForm is not null)
        {
          string description = optionInfo.Description is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(optionInfo.Description)}\"" : "null";
          stringBuilder.AppendLine($"        if (\"--{optionInfo.LongForm}\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase) && yielded.Add(\"--{optionInfo.LongForm}\"))");
          stringBuilder.AppendLine($"          yield return new global::TimeWarp.Nuru.CompletionCandidate(\"--{optionInfo.LongForm}\", {description}, global::TimeWarp.Nuru.CompletionType.Option);");
        }

        if (optionInfo.ShortForm is not null)
        {
          string description = optionInfo.Description is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(optionInfo.Description)}\"" : "null";
          stringBuilder.AppendLine($"        if (\"-{optionInfo.ShortForm}\".StartsWith(currentInput, global::System.StringComparison.OrdinalIgnoreCase) && yielded.Add(\"-{optionInfo.ShortForm}\"))");
          stringBuilder.AppendLine($"          yield return new global::TimeWarp.Nuru.CompletionCandidate(\"-{optionInfo.ShortForm}\", {description}, global::TimeWarp.Nuru.CompletionType.Option);");
        }
      }

      stringBuilder.AppendLine("      }");
    }

    stringBuilder.AppendLine("    }");
  }

  private static void EmitRunReplAsyncMethod(StringBuilder stringBuilder, AppModel appModel, string methodSuffix)
  {
    string providerClassName = $"GeneratedReplRouteProvider{methodSuffix}";

    stringBuilder.AppendLine($"  private static async global::System.Threading.Tasks.Task<int> RunReplAsync{methodSuffix}(global::TimeWarp.Nuru.NuruApp app, global::System.Threading.CancellationToken cancellationToken = default)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    global::TimeWarp.Nuru.IReplRouteProvider routeProvider = new {providerClassName}();");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.ReplOptions replOptions = app.ReplOptions ?? new global::TimeWarp.Nuru.ReplOptions();");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    try");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      return await global::TimeWarp.Nuru.ReplSession.RunAsync(");
    stringBuilder.AppendLine("        app,");
    stringBuilder.AppendLine("        replOptions,");
    stringBuilder.AppendLine("        routeProvider,");
    stringBuilder.AppendLine($"        static (nuruApp, args, ct) => ExecuteRouteAsync{methodSuffix}(nuruApp, args, ct, fromRepl: true),");
    stringBuilder.AppendLine("        app.LoggerFactory,");
    stringBuilder.AppendLine("        cancellationToken");
    stringBuilder.AppendLine("      ).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    finally");
    stringBuilder.AppendLine("    {");
    if (appModel.UseMicrosoftDependencyInjection)
    {
      stringBuilder.AppendLine($"      await global::TimeWarp.Nuru.NuruCommandLease.ResetSessionAsync(__serviceProvider{methodSuffix}).ConfigureAwait(false);");
    }
    else
    {
      stringBuilder.AppendLine("      await EndReplSessionServicesAsync().ConfigureAwait(false);");
    }

    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
  }

}
