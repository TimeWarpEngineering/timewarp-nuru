#region Purpose
// Emits shell completion support code.
// Generates the GeneratedShellCompletionProvider class for __complete callback.
#endregion

#region Design
// - Completion and help routes are excluded from the completion data collected for an app.
// - TryGetParameterInfo checks longer command prefixes first so `git push {remote}` wins over `git {repo}`.
// - Handler parameter types are emitted as typeof with nullable annotations dropped, so `int?` and `string?`
//   resolve to the registered type; unknown types emit null.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CompletionEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // SHELL COMPLETION SUPPORT (source-generated static data)");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();

    EmitGeneratedShellCompletionProvider(stringBuilder, appModel, methodSuffix, enumValues);
  }

  private static void EmitGeneratedShellCompletionProvider(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    IEnumerable<RouteDefinition> allRoutes = appModel.RoutesEquatableArray
      .Where(routeDefinition => !routeDefinition.OriginalPattern.StartsWith("__complete", StringComparison.Ordinal) &&
                  !routeDefinition.OriginalPattern.StartsWith("--generate-completion", StringComparison.Ordinal) &&
                  !routeDefinition.OriginalPattern.StartsWith("--install-completion", StringComparison.Ordinal));

    List<string> commandPrefixes = CompletionDataExtractor.ExtractCommandPrefixes(allRoutes);
    List<CompletionDataExtractor.OptionInfo> options = CompletionDataExtractor.ExtractOptions(allRoutes);
    List<CompletionDataExtractor.RouteOptionInfo> routeOptions = CompletionDataExtractor.ExtractRouteOptions(allRoutes);
    List<CompletionDataExtractor.ParameterInfo> parameters = CompletionDataExtractor.ExtractParameters(allRoutes);
    List<CompletionDataExtractor.EnumParameterInfo> enumParameters = CompletionDataExtractor.ExtractEnumParameters(allRoutes, enumValues);

    string className = $"GeneratedShellCompletionProvider{methodSuffix}";

    stringBuilder.AppendLine($"  private sealed class {className} : global::TimeWarp.Nuru.IShellCompletionProvider");
    stringBuilder.AppendLine("  {");

    stringBuilder.AppendLine("    private static readonly string[] CommandPrefixes =");
    stringBuilder.AppendLine("    [");
    foreach (string prefix in commandPrefixes.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
    {
      stringBuilder.AppendLine($"      \"{EmitterStringUtils.EscapeForStringLiteral(prefix)}\",");
    }

    stringBuilder.AppendLine("    ];");
    stringBuilder.AppendLine();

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

    stringBuilder.AppendLine();
    EmitGetCompletionsMethod(stringBuilder, commandPrefixes, options, routeOptions, parameters, enumParameters);
    stringBuilder.AppendLine();

    EmitTryGetParameterInfoMethod(stringBuilder, parameters, enumParameters);

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"  private static readonly global::TimeWarp.Nuru.IShellCompletionProvider __shellCompletionProvider{methodSuffix} = new {className}();");
  }

  private static void EmitGetCompletionsMethod(
    StringBuilder stringBuilder,
    List<string> commandPrefixes,
    List<CompletionDataExtractor.OptionInfo> options,
    List<CompletionDataExtractor.RouteOptionInfo> routeOptions,
    List<CompletionDataExtractor.ParameterInfo> parameters,
    List<CompletionDataExtractor.EnumParameterInfo> enumParameters)
  {
    stringBuilder.AppendLine("    public global::System.Collections.Generic.IEnumerable<global::TimeWarp.Nuru.CompletionCandidate> GetCompletions(int cursorIndex, string[] words)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      // The shell includes the app at index zero and may send words after the cursor.");
    stringBuilder.AppendLine("      bool hasTrailingSpace = cursorIndex >= words.Length;");
    stringBuilder.AppendLine("      int end = hasTrailingSpace ? words.Length : cursorIndex + 1;");
    stringBuilder.AppendLine("      string[] args = end > 1 ? words[1..end] : [];");
    stringBuilder.AppendLine();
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

  private static void EmitTryGetParameterInfoMethod(
    StringBuilder stringBuilder,
    List<CompletionDataExtractor.ParameterInfo> parameters,
    List<CompletionDataExtractor.EnumParameterInfo> enumParameters)
  {
    stringBuilder.AppendLine("    public bool TryGetParameterInfo(int cursorIndex, string[] words, out string? parameterName, out global::System.Type? parameterType)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      parameterName = null;");
    stringBuilder.AppendLine("      parameterType = null;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (words.Length < 2 || cursorIndex < 1) return false;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      // Words before the cursor (excluding app name)");
    stringBuilder.AppendLine("      int precedingCount = global::System.Math.Min(cursorIndex - 1, words.Length - 1);");
    stringBuilder.AppendLine("      string prefix = string.Join(\" \", words, 1, precedingCount);");
    stringBuilder.AppendLine();

    IEnumerable<CompletionDataExtractor.ParameterInfo> orderedParameters = parameters
      .Where(eachParameterInfo => !string.IsNullOrEmpty(eachParameterInfo.CommandPrefix))
      .OrderByDescending(eachParameterInfo => eachParameterInfo.CommandPrefix.Split(' ').Length);

    foreach (CompletionDataExtractor.ParameterInfo parameterInfo in orderedParameters)
    {
      int cmdWordCount = parameterInfo.CommandPrefix.Split(' ').Length;
      string escapedPrefix = EmitterStringUtils.EscapeForStringLiteral(parameterInfo.CommandPrefix);

      stringBuilder.AppendLine($"      // Parameter '{parameterInfo.Name}' at position {parameterInfo.Position} for command '{escapedPrefix}'");
      stringBuilder.AppendLine($"      if (string.Equals(prefix, \"{escapedPrefix}\", global::System.StringComparison.OrdinalIgnoreCase) ||");
      stringBuilder.AppendLine($"          prefix.StartsWith(\"{escapedPrefix} \", global::System.StringComparison.OrdinalIgnoreCase))");
      stringBuilder.AppendLine("      {");
      stringBuilder.AppendLine($"        int paramPos = cursorIndex - 1 - {cmdWordCount};");
      string positionTest = parameterInfo.IsCatchAll ? $"paramPos >= {parameterInfo.Position}" : $"paramPos == {parameterInfo.Position}";
      stringBuilder.AppendLine($"        if ({positionTest})");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          parameterName = \"{parameterInfo.Name}\";");
      stringBuilder.AppendLine($"          parameterType = {EmitTypeOf(parameterInfo.ClrTypeName)};");
      stringBuilder.AppendLine("          return true;");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine("      }");
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return false;");
    stringBuilder.AppendLine("    }");
  }

  private static string EmitTypeOf(string? clrTypeName)
  {
    if (string.IsNullOrEmpty(clrTypeName))
      return "null";

    return $"typeof({clrTypeName!.TrimEnd('?')})";
  }
}
