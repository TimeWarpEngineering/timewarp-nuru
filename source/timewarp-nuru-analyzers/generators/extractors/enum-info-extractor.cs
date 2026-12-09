#region Purpose
// Resolves enum member names up front into an equatable set so the emit stage does not need the live
// Compilation.
#endregion

#region Design
// - The provider is combined with CompilationProvider and re-executes on every edit, but its output is value-
//   equatable, so the emit stage is cached while enum shapes are unchanged.
// - It must gather the union of every type-name string an emitter may later resolve
//   (CompletionDataExtractor.ExtractEnumParameters and CapabilitiesEmitter.ExtractEnumValues), because a
//   missing enum silently drops AllowedValues and completion values. A superset is harmless.
// - Type-name normalization must match the normalization the emitters apply to their lookup keys.
// - A nested type's display name is not its metadata name, so GetTypeByMetadataName misses it; the fallback
//   walks namespaces and types segment by segment, matching name and generic arity.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class EnumInfoExtractor
{
  public static EquatableArray<EnumInfo> Resolve(GeneratorModel? model, Compilation compilation, CancellationToken cancellationToken)
  {
    if (model is null)
      return [];

    HashSet<string> candidates = [with(StringComparer.Ordinal)];

    foreach (RouteDefinition route in EnumerateRoutes(model))
    {
      cancellationToken.ThrowIfCancellationRequested();

      if (route.Handler is not null)
      {
        foreach (ParameterBinding param in route.Handler.Parameters)
          AddCandidate(candidates, param.ParameterTypeName);
      }

      foreach (ParameterDefinition param in route.Parameters)
        AddCandidate(candidates, param.ResolvedClrTypeName);

      foreach (OptionDefinition option in route.Options)
        AddCandidate(candidates, option.ResolvedClrTypeName);
    }

    if (candidates.Count == 0)
      return [];

    List<EnumInfo> result = [];
    foreach (string typeName in candidates)
    {
      cancellationToken.ThrowIfCancellationRequested();

      INamedTypeSymbol? typeSymbol = ResolveEnumSymbol(compilation, typeName);
      if (typeSymbol is null)
        continue;

      EquatableArray<string> members =
      [
        .. typeSymbol.GetMembers()
          .OfType<IFieldSymbol>()
          .Where(f => f.HasConstantValue)
          .Select(f => f.Name)
      ];

      if (members.Length > 0)
        result.Add(new EnumInfo(typeName, members));
    }

    return [.. result];
  }

  public static IReadOnlyDictionary<string, ImmutableArray<string>> BuildLookup(EquatableArray<EnumInfo> enumInfo)
  {
    Dictionary<string, ImmutableArray<string>> lookup = [with(StringComparer.Ordinal)];
    foreach (EnumInfo info in enumInfo)
      lookup[info.MetadataTypeName] = info.MemberNames;

    return lookup;
  }

  public static string Normalize(string typeName)
  {
    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      typeName = typeName[8..];

    while (true)
    {
      if (typeName.EndsWith('?', StringComparison.Ordinal))
      {
        typeName = typeName[..^1];
        continue;
      }

      if (typeName.EndsWith("[]", StringComparison.Ordinal))
      {
        typeName = typeName[..^2];
        continue;
      }

      if (TryUnwrapCollectionTypeArgument(typeName, out string elementType))
      {
        typeName = elementType;
        if (typeName.StartsWith("global::", StringComparison.Ordinal))
          typeName = typeName[8..];
        continue;
      }

      break;
    }

    return typeName;
  }

  private static bool TryUnwrapCollectionTypeArgument(string typeName, out string elementType)
  {
    elementType = "";

    string[] prefixes =
    [
      "System.Collections.Generic.IEnumerable<",
      "System.Collections.Generic.IList<",
      "System.Collections.Generic.ICollection<",
      "IEnumerable<",
      "IList<",
      "ICollection<"
    ];

    foreach (string prefix in prefixes)
    {
      if (typeName.StartsWith(prefix, StringComparison.Ordinal) && typeName.EndsWith('>', StringComparison.Ordinal))
      {
        elementType = typeName[prefix.Length..^1];
        return elementType.Length > 0;
      }
    }

    return false;
  }

  private static INamedTypeSymbol? ResolveEnumSymbol(Compilation compilation, string typeName)
  {
    INamedTypeSymbol? byMetadata = compilation.GetTypeByMetadataName(typeName);
    if (byMetadata is not null)
      return byMetadata.TypeKind == TypeKind.Enum ? byMetadata : null;

    List<(string Name, int Arity)>? segments = SplitTypeName(typeName);
    if (segments is null || segments.Count < 2)
      return null;

    return FindEnum(compilation.GlobalNamespace, segments, 0);
  }

  private static INamedTypeSymbol? FindEnum(INamespaceOrTypeSymbol container, List<(string Name, int Arity)> segments, int index)
  {
    (string name, int arity) = segments[index];
    bool isLast = index == segments.Count - 1;

    foreach (ISymbol member in container.GetMembers(name))
    {
      if (member is INamedTypeSymbol type && type.Arity == arity)
      {
        if (isLast)
        {
          if (type.TypeKind == TypeKind.Enum)
            return type;
        }
        else if (FindEnum(type, segments, index + 1) is INamedTypeSymbol nested)
        {
          return nested;
        }
      }
      else if (!isLast && arity == 0 && member is INamespaceSymbol ns
        && FindEnum(ns, segments, index + 1) is INamedTypeSymbol inNamespace)
      {
        return inNamespace;
      }
    }

    return null;
  }

  private static List<(string Name, int Arity)>? SplitTypeName(string typeName)
  {
    List<(string Name, int Arity)> segments = [];
    int depth = 0;
    int arity = 0;
    int nameEnd = -1;
    int start = 0;

    for (int i = 0; i <= typeName.Length; i++)
    {
      char c = i < typeName.Length ? typeName[i] : '.';
      switch (c)
      {
        case '<' or '(' or '[':
          if (depth == 0 && c == '<')
          {
            nameEnd = i;
            arity = 1;
          }

          depth++;
          break;
        case '>' or ')' or ']':
          depth--;
          if (depth < 0)
            return null;
          break;
        case ',' when depth == 1 && nameEnd >= 0:
          arity++;
          break;
        case '.' when depth == 0:
          string name = typeName[start..(nameEnd >= 0 ? nameEnd : i)].Trim();
          if (name.StartsWith('@', StringComparison.Ordinal))
            name = name[1..];
          if (name.Length == 0)
            return null;

          segments.Add((name, nameEnd >= 0 ? arity : 0));
          start = i + 1;
          nameEnd = -1;
          arity = 0;
          break;
      }
    }

    return depth == 0 ? segments : null;
  }

  private static void AddCandidate(HashSet<string> candidates, string? typeName)
  {
    if (string.IsNullOrEmpty(typeName))
      return;

    string normalized = Normalize(typeName!);
    if (normalized.Length > 0)
      candidates.Add(normalized);
  }

  private static IEnumerable<RouteDefinition> EnumerateRoutes(GeneratorModel model)
  {
    foreach (AppModel app in model.Apps)
    {
      foreach (RouteDefinition route in app.Routes)
        yield return route;
    }

    foreach (RouteDefinition endpoint in model.Endpoints)
      yield return endpoint;
  }
}
