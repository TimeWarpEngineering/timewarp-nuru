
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
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class RouteHelpEmitter
{
  public static void EmitPerRouteHelpCheck(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    HashSet<RouteDefinition>? sharedPrefixHelpRoutes = null,
    int indent = 4)
  {
    if (route.HasRawCatchAll)
      return;

    if (sharedPrefixHelpRoutes?.Contains(route) == true)
      return;

    string indentStr = new(' ', indent);

    List<string> literalPrefix = GetLiteralPrefix(route);

    if (literalPrefix.Count == 0)
      return;

    string helpPattern = BuildHelpArgsPattern(literalPrefix);

    sb.AppendLine($"{indentStr}// Per-route help [{routeIndex}]: {route.FullPattern} --help");
    sb.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
    sb.AppendLine($"{indentStr}" + "{");

    EmitRouteHelpContent(sb, route, indent + 2);

    sb.AppendLine($"{indentStr}  return 0;");
    sb.AppendLine($"{indentStr}" + "}");
    sb.AppendLine();
  }

  public static HashSet<RouteDefinition> EmitSharedPrefixHelpChecks(
    StringBuilder sb,
    IEnumerable<RouteDefinition> routes,
    int indent = 4)
  {
    HashSet<RouteDefinition> covered = [with(ReferenceEqualityComparer.Instance)];
    string indentStr = new(' ', indent);

    List<(RouteDefinition Route, string Key, List<string> Prefix)> prefixed = [];
    foreach (RouteDefinition route in routes)
    {
      List<string> prefix = GetLiteralPrefix(route);
      if (route.HasRawCatchAll || prefix.Count == 0)
        continue;

      prefixed.Add((route, string.Join('\u001f', prefix), prefix));
    }

    foreach (IGrouping<string, (RouteDefinition Route, string Key, List<string> Prefix)> group in
      prefixed.GroupBy(entry => entry.Key, StringComparer.Ordinal))
    {
      List<(RouteDefinition Route, string Key, List<string> Prefix)> matches = [.. group];
      if (matches.Count < 2)
        continue;

      List<RouteDefinition> ordered =
      [
        .. matches
          .Select(entry => entry.Route)
          .OrderByDescending(route => route.ComputedSpecificity)
      ];

      string helpPattern = BuildHelpArgsPattern(matches[0].Prefix);
      string patterns = string.Join(", ", ordered.Select(route => route.FullPattern));

      sb.AppendLine($"{indentStr}// Shared-prefix help: {patterns}");
      sb.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
      sb.AppendLine($"{indentStr}" + "{");

      for (int index = 0; index < ordered.Count; index++)
      {
        if (index > 0)
          sb.AppendLine($"{indentStr}  app.Terminal.WriteLine();");

        EmitRouteHelpContent(sb, ordered[index], indent + 2);
        covered.Add(ordered[index]);
      }

      sb.AppendLine($"{indentStr}  return 0;");
      sb.AppendLine($"{indentStr}" + "}");
      sb.AppendLine();
    }

    return covered;
  }

  private static string BuildHelpArgsPattern(IReadOnlyList<string> literalPrefix)
  {
    StringBuilder patternBuilder = new();
    patternBuilder.Append('[');
    foreach (string literal in literalPrefix)
    {
      patternBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(literal)}\", ");
    }

    string helpFormsPattern = string.Join(" or ", BuiltInFlags.HelpForms.Select(form => $"\"{form}\""));
    patternBuilder.Append($"{helpFormsPattern}]");
    return patternBuilder.ToString();
  }

  internal static List<string> GetLiteralPrefix(RouteDefinition route)
  {
    List<string> literals = [];

    if (!string.IsNullOrEmpty(route.GroupPrefix))
    {
      literals.AddRange(route.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    foreach (SegmentDefinition segment in route.Segments)
    {
      if (segment is LiteralDefinition literal)
      {
        literals.Add(literal.Value);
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

  private static void EmitRouteHelpContent(StringBuilder sb, RouteDefinition route, int indent)
  {
    string indentStr = new(' ', indent);

    string pattern = HelpPatternHelper.BuildPatternDisplay(route);
    sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(pattern)}\");");

    if (!string.IsNullOrEmpty(route.Description))
    {
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(route.Description)}\");");
    }

    List<ParameterDefinition> parameters = [.. route.Parameters];
    if (parameters.Count > 0)
    {
      bool anyDescriptions = parameters.Any(p => !string.IsNullOrEmpty(p.Description));

      sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Parameters:\");");
      sb.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
      sb.AppendLine($"{indentStr}  .AddKeyColumn(\"Name\")");
      sb.AppendLine($"{indentStr}  .AddKeyColumn(\"Required\")");
      sb.AppendLine($"{indentStr}  .AddKeyColumn(\"Type\")");
      if (anyDescriptions)
      {
        sb.AppendLine($"{indentStr}  .AddTextColumn(\"Description\")");
      }

      foreach (ParameterDefinition param in parameters)
      {
        string name = param.Name;
        if (param.IsRaw)
          name = $"**{name}";
        else if (param.IsCatchAll)
          name = $"*{name}";

        string required = param.IsOptional ? "No" : "Yes";
        string type;
        if (param.IsRaw && !param.HasTypeConstraint)
          type = "string[]";
        else if (param.HasTypeConstraint && param.TypeConstraint is not null)
          type = param.TypeConstraint;
        else
          type = "string";

        if (anyDescriptions)
        {
          string description = param.Description ?? "";
          sb.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
        }
        else
        {
          sb.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(name)}\", \"{EmitterStringUtils.EscapeForStringLiteral(required)}\", \"{EmitterStringUtils.EscapeForStringLiteral(type)}\")");
        }
      }

      sb.AppendLine($"{indentStr});");
    }

    IEnumerable<OptionDefinition> options = route.Options.ToList();
    if (options.Any())
    {
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Options:\");");
      sb.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
      sb.AppendLine($"{indentStr}  .AddKeyColumn(\"Option\")");
      sb.AppendLine($"{indentStr}  .AddTextColumn(\"Description\")");

      foreach (OptionDefinition option in options)
      {
        string optionDisplay = (option.LongForm, option.ShortForm) switch
        {
          (not null, not null) => $"--{option.LongForm}, -{option.ShortForm}",
          (not null, null) => $"--{option.LongForm}",
          (null, not null) => $"-{option.ShortForm}",
          _ => "[invalid]"
        };

        if (option.ExpectsValue)
        {
          string valueName = option.ParameterName ?? "value";
          if (option.ParameterIsOptional)
          {
            optionDisplay += $" [{valueName}]";
          }
          else
          {
            optionDisplay += $" <{valueName}>";
          }
        }

        string description = option.Description ?? (option.IsOptional ? "(optional)" : "");

        sb.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(optionDisplay)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
      }

      sb.AppendLine($"{indentStr});");
    }

    if (route.HasExamples)
    {
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Examples:\");");

      foreach (ExampleDefinition example in route.Examples)
      {
        sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(example.Command)}\");");

        if (!string.IsNullOrEmpty(example.Description))
        {
          sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"    \" + \"{EmitterStringUtils.EscapeForStringLiteral(example.Description)}\".Dim());");
        }
      }
    }

    sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");
    sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"Values may come from --json-args.\");");
  }

  public static void EmitGroupHelpChecks(
    StringBuilder sb,
    IEnumerable<RouteDefinition> routes,
    int indent = 4)
  {
    string indentStr = new(' ', indent);

    IEnumerable<IGrouping<string, RouteDefinition>> groups = routes
      .Where(r => !string.IsNullOrEmpty(r.GroupPrefix))
      .GroupBy(r => r.GroupPrefix!, StringComparer.OrdinalIgnoreCase);

    foreach (IGrouping<string, RouteDefinition> group in groups)
    {
      string groupPrefix = group.Key;
      List<RouteDefinition> groupRoutes = [.. group];

      string[] words = groupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

      if (groupRoutes.Any(route => route.HasRawCatchAll && LiteralPrefixEquals(GetLiteralPrefix(route), words)))
        continue;

      string helpPattern = BuildHelpArgsPattern(words);

      sb.AppendLine($"{indentStr}// Group-level help: {groupPrefix} --help");
      sb.AppendLine($"{indentStr}if (routeArgs is {helpPattern})");
      sb.AppendLine($"{indentStr}" + "{");

      EmitGroupHelpContent(sb, groupPrefix, groupRoutes, indent + 2);

      sb.AppendLine($"{indentStr}  return 0;");
      sb.AppendLine($"{indentStr}" + "}");
      sb.AppendLine();
    }
  }

  private static void EmitGroupHelpContent(
    StringBuilder sb,
    string groupPrefix,
    List<RouteDefinition> routes,
    int indent)
  {
    string indentStr = new(' ', indent);

    sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"{EmitterStringUtils.EscapeForStringLiteral(groupPrefix)} commands:\");");

    string? groupDescription = routes
      .Select(route => route.FindGroupDescription(groupPrefix))
      .FirstOrDefault(description => description is not null);
    if (groupDescription is not null)
    {
      sb.AppendLine($"{indentStr}app.Terminal.WriteLine(\"  {EmitterStringUtils.EscapeForStringLiteral(groupDescription)}\");");
    }

    sb.AppendLine($"{indentStr}app.Terminal.WriteLine();");

    sb.AppendLine($"{indentStr}app.Terminal.WriteTable(table => table");
    sb.AppendLine($"{indentStr}  .AddKeyColumn(\"Command\")");
    sb.AppendLine($"{indentStr}  .AddTextColumn(\"Description\")");

    foreach (RouteDefinition route in routes)
    {
      string pattern = HelpPatternHelper.BuildPatternDisplay(route);

      string displayPattern = pattern;
      if (displayPattern.StartsWith(groupPrefix, StringComparison.OrdinalIgnoreCase))
      {
        displayPattern = displayPattern[groupPrefix.Length..].TrimStart();
      }

      string description = route.Description ?? "";

      sb.AppendLine($"{indentStr}  .AddRow(\"{EmitterStringUtils.EscapeForStringLiteral(displayPattern)}\", \"{EmitterStringUtils.EscapeForStringLiteral(description)}\")");
    }

    sb.AppendLine($"{indentStr});");
  }

}
