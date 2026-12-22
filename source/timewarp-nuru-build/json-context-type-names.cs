#region Purpose
// Gives a JsonSerializable registration its own TypeInfoPropertyName when the STJ source
// generator would name two types the same, which is warning SYSLIB1031.
#endregion

#region Design
// STJ names a type's metadata property from its simple name: GetSymbol.Response and
// GetMembers.Response are both "Response", and OneOf<GetSymbol.Response, X> is
// "OneOfResponseX". The collision also counts types STJ reaches through members, so the
// registered types are resolved to symbols and their member graph is walked. Every type in
// a colliding group is registered with a name built from its full name; a registered type
// gets the name on its own attribute, a reached type gets an extra registration. Types that
// do not collide keep the default name. A type name that does not resolve is registered
// as before, without a graph. The graph walk skips static, JsonIgnore and non-public members, includes
// a public field only with JsonInclude, stops at enums and System types, and follows type arguments and
// array elements. An extra registration is made only for a reached type the generated context can name
// with typeof: public, or internal to this compilation. The default name mirrors the STJ source
// generator (generic arguments appended, arrays as Array or ArrayND); renamed names are made unique
// with a numeric suffix.
#endregion

namespace TimeWarp.Nuru.Build;

internal sealed record JsonContextRegistration(string TypeName, string? TypeInfoPropertyName);

internal static class JsonContextTypeNames
{
  internal static IReadOnlyList<JsonContextRegistration> Assign(Compilation compilation, IEnumerable<string> typeNames)
  {
    List<string> roots = [.. typeNames.OrderBy(name => name, StringComparer.Ordinal)];
    if (roots.Count == 0)
      return [];

    SemanticModel? semanticModel = compilation.SyntaxTrees.FirstOrDefault() is SyntaxTree syntaxTree
      ? compilation.GetSemanticModel(syntaxTree)
      : null;

    Dictionary<string, ITypeSymbol> rootSymbols = [with(StringComparer.Ordinal)];
    HashSet<ITypeSymbol> reached = [with(SymbolEqualityComparer.Default)];
    foreach (string root in roots)
    {
      if (semanticModel is null || Resolve(semanticModel, root) is not ITypeSymbol typeSymbol)
        continue;

      rootSymbols[root] = typeSymbol;
      Visit(typeSymbol, reached);
    }

    HashSet<ITypeSymbol> renamed = [with(SymbolEqualityComparer.Default)];
    foreach (IGrouping<string, ITypeSymbol> grouping in reached.GroupBy(DefaultName, StringComparer.Ordinal))
    {
      if (grouping.Skip(1).Any())
        renamed.UnionWith(grouping);
    }

    HashSet<string> usedNames = [with(StringComparer.Ordinal)];
    List<JsonContextRegistration> registrations = [];
    HashSet<ITypeSymbol> registered = [with(SymbolEqualityComparer.Default)];
    foreach (string root in roots)
    {
      string? propertyName = null;
      if (rootSymbols.TryGetValue(root, out ITypeSymbol? typeSymbol) && registered.Add(typeSymbol) && renamed.Contains(typeSymbol))
        propertyName = UniqueName(typeSymbol, usedNames);

      registrations.Add(new JsonContextRegistration(root, propertyName));
    }

    foreach (ITypeSymbol symbolTypeSymbol in renamed
      .Where(typeSymbol => !registered.Contains(typeSymbol) && IsAccessible(typeSymbol, compilation.Assembly))
      .OrderBy(Display, StringComparer.Ordinal))
    {
      registrations.Add(new JsonContextRegistration(Display(symbolTypeSymbol), UniqueName(symbolTypeSymbol, usedNames)));
    }

    return registrations;
  }

  private static ITypeSymbol? Resolve(SemanticModel semanticModel, string typeName)
  {
    TypeSyntax typeSyntax = SyntaxFactory.ParseTypeName(typeName);
    ITypeSymbol? typeSymbol = semanticModel.GetSpeculativeTypeInfo(0, typeSyntax, SpeculativeBindingOption.BindAsTypeOrNamespace).Type;
    return typeSymbol is null or IErrorTypeSymbol ? null : typeSymbol;
  }

  private static void Visit(ITypeSymbol typeSymbol, HashSet<ITypeSymbol> reached)
  {
    if (typeSymbol is ITypeParameterSymbol or IErrorTypeSymbol or IPointerTypeSymbol or IDynamicTypeSymbol)
      return;

    if (!reached.Add(typeSymbol))
      return;

    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      Visit(arrayTypeSymbol.ElementType, reached);
      return;
    }

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
      return;

    foreach (ITypeSymbol argumentTypeSymbol in namedTypeSymbol.TypeArguments)
      Visit(argumentTypeSymbol, reached);

    if (namedTypeSymbol.TypeKind == TypeKind.Enum || IsFrameworkType(namedTypeSymbol))
      return;

    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol;
         currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object;
         currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (ISymbol memberSymbol in currentNamedTypeSymbol.GetMembers())
      {
        if (memberSymbol.IsStatic || HasAttribute(memberSymbol, "JsonIgnoreAttribute"))
          continue;

        if (memberSymbol is IPropertySymbol { IsIndexer: false, DeclaredAccessibility: Accessibility.Public } propertySymbol
            && propertySymbol.GetMethod?.DeclaredAccessibility == Accessibility.Public)
        {
          Visit(propertySymbol.Type, reached);
        }
        else if (memberSymbol is IFieldSymbol { DeclaredAccessibility: Accessibility.Public } fieldSymbol
                 && HasAttribute(fieldSymbol, "JsonIncludeAttribute"))
        {
          Visit(fieldSymbol.Type, reached);
        }
      }
    }
  }

  private static bool IsFrameworkType(INamedTypeSymbol namedTypeSymbol)
  {
    string? ns = namedTypeSymbol.ContainingNamespace?.ToDisplayString();
    return ns is not null && (ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal));
  }

  private static bool HasAttribute(ISymbol symbol, string attributeName) =>
    symbol.GetAttributes().Any(attributeData => attributeData.AttributeClass?.Name == attributeName);

  private static string DefaultName(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      string suffix = arrayTypeSymbol.Rank == 1 ? "Array" : $"Array{arrayTypeSymbol.Rank}D";
      return DefaultName(arrayTypeSymbol.ElementType) + suffix;
    }

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol || !namedTypeSymbol.IsGenericType)
      return typeSymbol.Name;

    StringBuilder nameStringBuilder = new(namedTypeSymbol.Name);
    foreach (ITypeSymbol argumentTypeSymbol in TypeArgumentsInScope(namedTypeSymbol))
      nameStringBuilder.Append(DefaultName(argumentTypeSymbol));

    return nameStringBuilder.ToString();
  }

  private static IEnumerable<ITypeSymbol> TypeArgumentsInScope(INamedTypeSymbol namedTypeSymbol)
  {
    IEnumerable<ITypeSymbol> outer = namedTypeSymbol.ContainingType is INamedTypeSymbol containerNamedTypeSymbol
      ? TypeArgumentsInScope(containerNamedTypeSymbol)
      : [];
    return outer.Concat(namedTypeSymbol.TypeArguments);
  }

  private static string UniqueName(ITypeSymbol typeSymbol, HashSet<string> usedNames)
  {
    StringBuilder nameStringBuilder = new();
    foreach (char character in Display(typeSymbol).Replace("global::", ""))
    {
      if (char.IsLetterOrDigit(character))
        nameStringBuilder.Append(character);
      else if (nameStringBuilder.Length > 0 && nameStringBuilder[^1] != '_')
        nameStringBuilder.Append('_');
    }

    string candidate = nameStringBuilder.ToString().TrimEnd('_');
    string unique = candidate;
    for (int suffix = 2; !usedNames.Add(unique); suffix++)
      unique = candidate + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);

    return unique;
  }

  private static string Display(ITypeSymbol typeSymbol) =>
    typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

  private static bool IsAccessible(ITypeSymbol typeSymbol, IAssemblySymbol assemblySymbol)
  {
    switch (typeSymbol)
    {
      case IArrayTypeSymbol arrayTypeSymbol:
        return IsAccessible(arrayTypeSymbol.ElementType, assemblySymbol);
      case INamedTypeSymbol namedTypeSymbol:
        for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
        {
          bool visible = currentNamedTypeSymbol.DeclaredAccessibility == Accessibility.Public
            || (currentNamedTypeSymbol.DeclaredAccessibility == Accessibility.Internal
                && SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.ContainingAssembly, assemblySymbol));
          if (!visible)
            return false;
        }

        return namedTypeSymbol.TypeArguments.All(eachTypeSymbol => IsAccessible(eachTypeSymbol, assemblySymbol));
      default:
        return false;
    }
  }
}
