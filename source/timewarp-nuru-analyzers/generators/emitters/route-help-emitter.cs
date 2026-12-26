
#region Purpose
// Emit help text for "command --help", including every route that shares that literal prefix.
#endregion

#region Design
// A help invocation matches routes whose leading literal segments equal the typed words.
// One match prints that route. Two or more print each route, most specific first, in the
// same per-route layout. Longer commands (deploy status) and near-prefixes (deployment)
// are different literal sequences, so they stay out. Group-prefix words are part of the
// leading literals, which keeps another group's routes out of this invocation.
// Shared-prefix help is emitted before group-summary help so an empty subcommand and
// {env} under the same group prefix still print per-route blocks.
// A raw catch-all ({**name}) is left out of per-route help, shared-prefix help, and the
// group summary when its literal prefix equals the group's words: "tail --help" is an
// argument. A raw route with further literals (commit {**args} under group git) still
// leaves "git --help" as the group summary.
// - The per-route help check runs at the start of each route's matching block; routes already printed by a
//   shared-prefix check skip it so arguments are not handled twice.
// - A route's literal prefix is the group prefix literals plus the pattern literals up to the first parameter
//   or option; a route with no literals has no per-route help.
// - Group prefix comparison is case-insensitive.
// - The Description column of the parameters table is shown only when at least one parameter has a
//   description.
// - Examples are full-width lines, not a table, because a table cell would wrap the command in a narrow
//   terminal.
// - Group help shows the original pattern without the group prefix; the header already names the group.
//   Its Command and Description columns come from HelpCommandTableColumns, the sizing policy shared
//   with the root command lists (task 627).
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class RouteHelpEmitter
{
  public static void EmitPerRouteHelpCheck(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    HashSet<RouteDefinition>? sharedPrefixHelpRoutes = null,
    int indent = 4)
  {
    if (routeDefinition.HasRawCatchAll)
      return;

    if (sharedPrefixHelpRoutes?.Contains(routeDefinition) == true)
      return;

    string indentStr = new(' ', indent);

    List<string> literalPrefix = GetLiteralPrefix(routeDefinition);

    if (literalPrefix.Count == 0)
      return;

    string helpPattern = BuildHelpArgsPattern(literalPrefix);

    stringBuilder.AppendLine($"{indentStr}// Per-route help [{routeIndex}]: {routeDefinition.FullPattern} --help");
    stringBuilder.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
    stringBuilder.AppendLine($"{indentStr}" + "{");

    EmitRouteHelpContent(stringBuilder, routeDefinition, indent + 2);

    stringBuilder.AppendLine($"{indentStr}  return 0;");
    stringBuilder.AppendLine($"{indentStr}" + "}");
    stringBuilder.AppendLine();
  }

  public static HashSet<RouteDefinition> EmitSharedPrefixHelpChecks(
    StringBuilder stringBuilder,
    IEnumerable<RouteDefinition> routes,
    int indent = 4)
  {
    HashSet<RouteDefinition> covered = [with(ReferenceEqualityComparer.Instance)];
    string indentStr = new(' ', indent);

    List<(RouteDefinition Route, string Key, List<string> Prefix)> prefixed = [];
    foreach (RouteDefinition routeDefinition in routes)
    {
      List<string> prefix = GetLiteralPrefix(routeDefinition);
      if (routeDefinition.HasRawCatchAll || prefix.Count == 0)
        continue;

      prefixed.Add((routeDefinition, string.Join('\u001f', prefix), prefix));
    }

    foreach (IGrouping<string, (RouteDefinition Route, string Key, List<string> Prefix)> grouping in
      prefixed.GroupBy(entry => entry.Key, StringComparer.Ordinal))
    {
      List<(RouteDefinition Route, string Key, List<string> Prefix)> matches = [.. grouping];
      if (matches.Count < 2)
        continue;

      List<RouteDefinition> ordered =
      [
        .. matches
          .Select(entry => entry.Route)
          .OrderByDescending(eachRouteDefinition => eachRouteDefinition.ComputedSpecificity)
      ];

      string helpPattern = BuildHelpArgsPattern(matches[0].Prefix);
      string patterns = string.Join(", ", ordered.Select(eachRouteDefinition => eachRouteDefinition.FullPattern));

      stringBuilder.AppendLine($"{indentStr}// Shared-prefix help: {patterns}");
      stringBuilder.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
      stringBuilder.AppendLine($"{indentStr}" + "{");

      for (int index = 0; index < ordered.Count; index++)
      {
        if (index > 0)
          stringBuilder.AppendLine($"{indentStr}  app.Terminal.WriteLine();");

        EmitRouteHelpContent(stringBuilder, ordered[index], indent + 2);
        covered.Add(ordered[index]);
      }

      stringBuilder.AppendLine($"{indentStr}  return 0;");
      stringBuilder.AppendLine($"{indentStr}" + "}");
      stringBuilder.AppendLine();
    }

    return covered;
  }

  private static string BuildHelpArgsPattern(IReadOnlyList<string> literalPrefix)
  {
    StringBuilder patternStringBuilder = new();
    patternStringBuilder.Append('[');
    foreach (string literal in literalPrefix)
    {
      patternStringBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(literal)}\", ");
    }

    string helpFormsPattern = string.Join(" or ", BuiltInFlags.HelpForms.Select(form => $"\"{form}\""));
    patternStringBuilder.Append($"{helpFormsPattern}]");
    return patternStringBuilder.ToString();
  }

  internal static List<string> GetLiteralPrefix(RouteDefinition routeDefinition)
  {
    List<string> literals = [];

    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      literals.AddRange(routeDefinition.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      if (segmentDefinition is LiteralDefinition literalDefinition)
      {
        literals.Add(literalDefinition.Value);
      }
      else
      {
        break;
      }
    }

    return literals;
  }

  private static bool LiteralPrefixEquals(List<string> prefix, string[] words) =>
    prefix.Count == words.Length && prefix.SequenceEqual(words, StringComparer.OrdinalIgnoreCase);

  private static void EmitRouteHelpContent(StringBuilder stringBuilder, RouteDefinition routeDefinition, int indent)
  {
    string indentStr = new(' ', indent);

    string pattern = HelpPatternHelper.BuildPatternDisplay(routeDefinition);
    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(pattern)}\");");

    if (!string.IsNullOrEmpty(routeDefinition.Description))
    {
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Description)}\");");
    }

    if (routeDefinition.Details is not null)
    {
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Details)}\");");
    }

    List<ParameterDefinition> parameters = [.. routeDefinition.Parameters];
    if (parameters.Count > 0)
    {
      bool anyDescriptions = parameters.Any(eachParameterDefinition => !string.IsNullOrEmpty(eachParameterDefinition.Description));

      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Parameters:\");");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
      stringBuilder.AppendLine($"{indentStr}  .AddKeyColumn(\"Name\")");
      stringBuilder.AppendLine($"{indentStr}  .AddKeyColumn(\"Required\")");
      stringBuilder.AppendLine($"{indentStr}  .AddKeyColumn(\"Type\")");
      if (anyDescriptions)
      {
        stringBuilder.AppendLine($"{indentStr}  .AddTextColumn(\"Description\")");
      }

      foreach (ParameterDefinition parameterDefinition in parameters)
      {
        string name = parameterDefinition.Name;
        if (parameterDefinition.IsRaw)
          name = $"**{name}";
        else if (parameterDefinition.IsCatchAll)
          name = $"*{name}";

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
          stringBuilder.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
        }
        else
        {
          stringBuilder.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\")");
        }
      }

      stringBuilder.AppendLine($"{indentStr});");
    }

    IEnumerable<OptionDefinition> options = routeDefinition.Options.ToList();
    if (options.Any())
    {
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Options:\");");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
      stringBuilder.AppendLine($"{indentStr}  .AddKeyColumn(\"Option\")");
      stringBuilder.AppendLine($"{indentStr}  .AddTextColumn(\"Description\")");

      foreach (OptionDefinition optionDefinition in options)
      {
        string optionDisplay = (optionDefinition.LongForm, optionDefinition.ShortForm) switch
        {
          (not null, not null) => $"--{optionDefinition.LongForm}, -{optionDefinition.ShortForm}",
          (not null, null) => $"--{optionDefinition.LongForm}",
          (null, not null) => $"-{optionDefinition.ShortForm}",
          _ => "[invalid]"
        };

        if (optionDefinition.ExpectsValue)
        {
          string valueName = optionDefinition.ParameterName ?? "value";
          if (optionDefinition.ParameterIsOptional)
          {
            optionDisplay += $" [{valueName}]";
          }
          else
          {
            optionDisplay += $" <{valueName}>";
          }
        }

        string description = optionDefinition.Description ?? (optionDefinition.IsOptional ? "(optional)" : "");

        stringBuilder.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(optionDisplay)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
      }

      stringBuilder.AppendLine($"{indentStr});");
    }

    if (routeDefinition.HasExamples)
    {
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Examples:\");");

      foreach (ExampleDefinition exampleDefinition in routeDefinition.ExamplesEquatableArray)
      {
        stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Command)}\");");

        if (!string.IsNullOrEmpty(exampleDefinition.Description))
        {
          stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"    \" + \"{EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Description)}\".Dim());");
        }
      }
    }

    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");
    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Values may come from --json-args.\");");
  }

  public static void EmitGroupHelpChecks(
    StringBuilder stringBuilder,
    IEnumerable<RouteDefinition> routes,
    int indent = 4)
  {
    string indentStr = new(' ', indent);

    IEnumerable<IGrouping<string, RouteDefinition>> groups = routes
      .Where(routeDefinition => !string.IsNullOrEmpty(routeDefinition.GroupPrefix))
      .GroupBy(routeDefinition => routeDefinition.GroupPrefix!, StringComparer.OrdinalIgnoreCase);

    foreach (IGrouping<string, RouteDefinition> grouping in groups)
    {
      string groupPrefix = grouping.Key;
      List<RouteDefinition> groupRoutes = [.. grouping];

      string[] words = groupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

      if (groupRoutes.Any(routeDefinition => routeDefinition.HasRawCatchAll && LiteralPrefixEquals(GetLiteralPrefix(routeDefinition), words)))
        continue;

      string helpPattern = BuildHelpArgsPattern(words);

      stringBuilder.AppendLine($"{indentStr}// Group-level help: {groupPrefix} --help");
      stringBuilder.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
      stringBuilder.AppendLine($"{indentStr}" + "{");

      EmitGroupHelpContent(stringBuilder, groupPrefix, groupRoutes, indent + 2);

      stringBuilder.AppendLine($"{indentStr}  return 0;");
      stringBuilder.AppendLine($"{indentStr}" + "}");
      stringBuilder.AppendLine();
    }
  }

  private static void EmitGroupHelpContent(
    StringBuilder stringBuilder,
    string groupPrefix,
    List<RouteDefinition> routes,
    int indent)
  {
    string indentStr = new(' ', indent);

    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(groupPrefix)} commands:\");");

    string? groupDescription = routes
      .Select(eachRouteDefinition => eachRouteDefinition.FindGroupDescription(groupPrefix))
      .FirstOrDefault(description => description is not null);
    if (groupDescription is not null)
    {
      stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(groupDescription)}\");");
    }

    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteLine();");

    stringBuilder.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
    HelpCommandTableColumns.Emit(stringBuilder, indentStr + "  ", "app.Terminal", routes.Select(eachRouteDefinition => eachRouteDefinition.Description ?? ""));

    foreach (RouteDefinition routeDefinition in routes)
    {
      string pattern = HelpPatternHelper.BuildPatternDisplay(routeDefinition);

      string displayPattern = pattern;
      if (displayPattern.StartsWith(groupPrefix, StringComparison.OrdinalIgnoreCase))
      {
        displayPattern = displayPattern[groupPrefix.Length..].TrimStart();
      }

      string description = routeDefinition.Description ?? "";

      stringBuilder.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(displayPattern)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
    }

    stringBuilder.AppendLine($"{indentStr});");
  }

}
