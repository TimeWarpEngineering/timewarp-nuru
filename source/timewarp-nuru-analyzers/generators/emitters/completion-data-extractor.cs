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

    foreach (RouteDefinition routeDefinition in routes)
    {
      StringBuilder prefixStringBuilder = new();

      foreach (LiteralDefinition literalDefinition in routeDefinition.Literals)
      {
        if (prefixStringBuilder.Length > 0)
          prefixStringBuilder.Append(' ');
        prefixStringBuilder.Append(literalDefinition.Value);
      }

      if (prefixStringBuilder.Length > 0)
        prefixes.Add(prefixStringBuilder.ToString());
    }

    return [.. prefixes];
  }

  public static List<OptionInfo> ExtractOptions(IEnumerable<RouteDefinition> routes)
  {
    List<OptionInfo> options = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        options.Add(new OptionInfo(optionDefinition.LongForm, optionDefinition.ShortForm, optionDefinition.Description, optionDefinition.ExpectsValue, optionDefinition.TypeConstraint));
      }
    }

    return options;
  }

  public static List<RouteOptionInfo> ExtractRouteOptions(IEnumerable<RouteDefinition> routes)
  {
    List<RouteOptionInfo> routeOptions = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      if (!routeDefinition.Options.Any())
        continue;

      string cmdPrefix = string.Join(" ", routeDefinition.Literals.Select(literalDefinition => literalDefinition.Value));
      if (string.IsNullOrEmpty(cmdPrefix))
        continue;

      List<OptionInfo> options = [];
      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        options.Add(new OptionInfo(optionDefinition.LongForm, optionDefinition.ShortForm, optionDefinition.Description, optionDefinition.ExpectsValue, optionDefinition.TypeConstraint));
      }

      routeOptions.Add(new RouteOptionInfo(cmdPrefix, options));
    }

    return routeOptions;
  }

  public static List<ParameterInfo> ExtractParameters(IEnumerable<RouteDefinition> routes)
  {
    List<ParameterInfo> parameters = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      string cmdPrefix = string.Join(" ", routeDefinition.Literals.Select(literalDefinition => literalDefinition.Value));

      int position = 0;
      foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
      {
        string? clrTypeName = routeDefinition.HandlerDefinition?.ParametersEquatableArray
          .FirstOrDefault(parameterBinding =>
            parameterBinding.BindingSource is BindingSource.Parameter or BindingSource.CatchAll &&
            string.Equals(parameterBinding.SourceName, parameterDefinition.Name, StringComparison.OrdinalIgnoreCase))
          ?.ParameterTypeName;

        parameters.Add(new ParameterInfo(parameterDefinition.Name, parameterDefinition.TypeConstraint, parameterDefinition.Description, cmdPrefix, position, parameterDefinition.IsCatchAll, clrTypeName));
        position++;
      }
    }

    return parameters;
  }

  public static List<EnumParameterInfo> ExtractEnumParameters(IEnumerable<RouteDefinition> routes, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    List<EnumParameterInfo> result = [];

    foreach (RouteDefinition routeDefinition in routes)
    {
      if (routeDefinition.HandlerDefinition is null)
        continue;

      string cmdPrefix = string.Join(" ", routeDefinition.Literals.Select(literalDefinition => literalDefinition.Value));
      if (string.IsNullOrEmpty(cmdPrefix))
        continue;

      int position = 0;
      foreach (ParameterBinding parameterBinding in routeDefinition.HandlerDefinition.ParametersEquatableArray.Where(eachParameterBinding => eachParameterBinding.BindingSource == BindingSource.Parameter))
      {
        string typeName = EnumInfoExtractor.Normalize(parameterBinding.ParameterTypeName);

        if (enumValues.TryGetValue(typeName, out ImmutableArray<string> members) && members.Length > 0)
        {
          result.Add(new EnumParameterInfo(cmdPrefix, position, parameterBinding.ParameterName, [.. members]));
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
