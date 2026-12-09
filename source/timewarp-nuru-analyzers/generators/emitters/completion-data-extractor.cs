#region Purpose
// Extracts completion data from route definitions.
// Shared between ReplEmitter and CompletionEmitter.
#endregion

#region Design
// - A command prefix is the sequence of leading literal segments; route-specific options and parameters are
//   keyed by it.
// - Parameter position counts positional parameters only, matching the words after the command prefix.
// - Catch-all handler parameters have BindingSource.CatchAll after rebind.
// - Enum lookup normalizes the parameter type name before querying the Roslyn compilation.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CompletionDataExtractor
{
  public static List<string> ExtractCommandPrefixes(IEnumerable<RouteDefinition> routes)
  {
    HashSet<string> prefixes = [with(StringComparer.OrdinalIgnoreCase)];

    foreach (RouteDefinition route in routes)
    {
      StringBuilder prefix = new();

      foreach (LiteralDefinition literal in route.Literals)
      {
        if (prefix.Length > 0)
          prefix.Append(' ');
        prefix.Append(literal.Value);
      }

      if (prefix.Length > 0)
        prefixes.Add(prefix.ToString());
    }

    return [.. prefixes];
  }

  public static List<OptionInfo> ExtractOptions(IEnumerable<RouteDefinition> routes)
  {
    List<OptionInfo> options = [];

    foreach (RouteDefinition route in routes)
    {
      foreach (OptionDefinition opt in route.Options)
      {
        options.Add(new OptionInfo(opt.LongForm, opt.ShortForm, opt.Description, opt.ExpectsValue, opt.TypeConstraint));
      }
    }

    return options;
  }

  public static List<RouteOptionInfo> ExtractRouteOptions(IEnumerable<RouteDefinition> routes)
  {
    List<RouteOptionInfo> routeOptions = [];

    foreach (RouteDefinition route in routes)
    {
      if (!route.Options.Any())
        continue;

      string cmdPrefix = string.Join(" ", route.Literals.Select(l => l.Value));
      if (string.IsNullOrEmpty(cmdPrefix))
        continue;

      List<OptionInfo> options = [];
      foreach (OptionDefinition opt in route.Options)
      {
        options.Add(new OptionInfo(opt.LongForm, opt.ShortForm, opt.Description, opt.ExpectsValue, opt.TypeConstraint));
      }

      routeOptions.Add(new RouteOptionInfo(cmdPrefix, options));
    }

    return routeOptions;
  }

  public static List<ParameterInfo> ExtractParameters(IEnumerable<RouteDefinition> routes)
  {
    List<ParameterInfo> parameters = [];

    foreach (RouteDefinition route in routes)
    {
      string cmdPrefix = string.Join(" ", route.Literals.Select(l => l.Value));

      int position = 0;
      foreach (ParameterDefinition param in route.Parameters)
      {
        string? clrTypeName = route.Handler?.Parameters
          .FirstOrDefault(p =>
            p.Source is BindingSource.Parameter or BindingSource.CatchAll &&
            string.Equals(p.SourceName, param.Name, StringComparison.OrdinalIgnoreCase))
          ?.ParameterTypeName;

        parameters.Add(new ParameterInfo(param.Name, param.TypeConstraint, param.Description, cmdPrefix, position, param.IsCatchAll, clrTypeName));
        position++;
      }
    }

    return parameters;
  }

  public static List<EnumParameterInfo> ExtractEnumParameters(IEnumerable<RouteDefinition> routes, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    List<EnumParameterInfo> result = [];

    foreach (RouteDefinition route in routes)
    {
      if (route.Handler is null)
        continue;

      string cmdPrefix = string.Join(" ", route.Literals.Select(l => l.Value));
      if (string.IsNullOrEmpty(cmdPrefix))
        continue;

      int position = 0;
      foreach (ParameterBinding param in route.Handler.Parameters.Where(p => p.Source == BindingSource.Parameter))
      {
        string typeName = EnumInfoExtractor.Normalize(param.ParameterTypeName);

        if (enumValues.TryGetValue(typeName, out ImmutableArray<string> members) && members.Length > 0)
        {
          result.Add(new EnumParameterInfo(cmdPrefix, position, param.ParameterName, [.. members]));
        }

        position++;
      }
    }

    return result;
  }

  public sealed record OptionInfo(string? LongForm, string? ShortForm, string? Description, bool ExpectsValue, string? TypeConstraint);

  public sealed record ParameterInfo(
    string Name,
    string? TypeConstraint,
    string? Description,
    string CommandPrefix,
    int Position = 0,
    bool IsCatchAll = false,
    string? ClrTypeName = null);

  public sealed record EnumParameterInfo(string CommandPrefix, int Position, string ParameterName, List<string> Values);

  public sealed record RouteOptionInfo(string CommandPrefix, List<OptionInfo> Options);
}
