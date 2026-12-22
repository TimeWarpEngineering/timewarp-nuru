#region Purpose
// Finds the types inside a JSON member that its catalog schema publishes as strings (EndpointExtractor
// partial).
#endregion

#region Design
// JsonSchemaExporter publishes a node with no type when its type has a custom converter, because it cannot
// see what the converter writes. A type with its own [JsonConverter] (not the string-enum converter) that
// implements IParsable<TSelf> is a typed ID: its converter writes the string form the type parses. The
// generator finds those types here, at compile time, because the runtime library is AOT and trim analyzed
// and cannot inspect interfaces by reflection. The walk follows type arguments, array elements and the
// public instance properties of non-framework types, base types included. Over-including a type is
// harmless: the runtime transform only rewrites a node the exporter left untyped. A type the generated
// code cannot name (private or protected nesting) is skipped. "format":"uuid" is added when the type has a
// public instance Guid Value property, the shape the TimeWarp typed-ID generator emits; Nuru does not
// reference that generator.
// - A type the exporter publishes as a string is skipped when it uses the string-enum converter, which
//   already exports its names.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private const string JsonConverterAttributeMetadataName = "System.Text.Json.Serialization.JsonConverterAttribute";
  private const string JsonSerializationNamespace = "System.Text.Json.Serialization";

  private static EquatableArray<JsonStringType> FindJsonStringTypes(ITypeSymbol memberTypeSymbol)
  {
    List<JsonStringType> found = [];
    HashSet<ITypeSymbol> visited = [with(SymbolEqualityComparer.Default)];
    Stack<ITypeSymbol> pending = new();
    pending.Push(memberTypeSymbol);

    while (pending.Count > 0)
    {
      ITypeSymbol typeSymbol = pending.Pop();
      if (!visited.Add(typeSymbol))
        continue;

      if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
      {
        pending.Push(arrayTypeSymbol.ElementType);
        continue;
      }

      if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
        continue;

      if (IsJsonStringType(namedTypeSymbol))
      {
        if (IsNameableFromGeneratedCode(namedTypeSymbol))
        {
          string typeName = namedTypeSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          found.Add(new JsonStringType(typeName, HasGuidValue(namedTypeSymbol)));
        }

        continue;
      }

      foreach (ITypeSymbol argumentTypeSymbol in namedTypeSymbol.TypeArguments)
      {
        pending.Push(argumentTypeSymbol);
      }

      if (IsFrameworkType(namedTypeSymbol))
        continue;

      for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
      {
        foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
        {
          if (!propertySymbol.IsStatic && !propertySymbol.IsIndexer && propertySymbol.DeclaredAccessibility == Accessibility.Public)
            pending.Push(propertySymbol.Type);
        }
      }
    }

    return [.. found];
  }

  private static bool IsJsonStringType(INamedTypeSymbol namedTypeSymbol) =>
    HasCustomJsonConverter(namedTypeSymbol) && IsSelfParsable(namedTypeSymbol);

  private static bool HasCustomJsonConverter(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (!InheritsFrom(attributeData.AttributeClass, JsonConverterAttributeMetadataName))
        continue;

      return !(attributeData.ConstructorArguments is [{ Value: INamedTypeSymbol converterNamedTypeSymbol }]
        && converterNamedTypeSymbol.Name == "JsonStringEnumConverter"
        && converterNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == JsonSerializationNamespace);
    }

    return false;
  }

  private static bool InheritsFrom(INamedTypeSymbol? namedTypeSymbol, string metadataName)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.ToDisplayString() == metadataName)
        return true;
    }

    return false;
  }

  private static bool IsSelfParsable(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.AllInterfaces.Any(eachNamedTypeSymbol =>
      eachNamedTypeSymbol.Name == "IParsable"
      && eachNamedTypeSymbol.TypeArguments.Length == 1
      && eachNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "System"
      && SymbolEqualityComparer.Default.Equals(eachNamedTypeSymbol.TypeArguments[0], namedTypeSymbol));

  private static bool HasGuidValue(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.GetMembers("Value").OfType<IPropertySymbol>().Any(propertySymbol =>
      !propertySymbol.IsStatic
      && propertySymbol.DeclaredAccessibility == Accessibility.Public
      && propertySymbol.Type.ToDisplayString() == "System.Guid");

  private static bool IsFrameworkType(INamedTypeSymbol namedTypeSymbol)
  {
    string? ns = namedTypeSymbol.ContainingNamespace?.ToDisplayString();
    return ns is not null && (ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal) || ns.StartsWith("Microsoft.", StringComparison.Ordinal));
  }

  private static bool IsNameableFromGeneratedCode(INamedTypeSymbol namedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.ContainingType)
    {
      if (currentNamedTypeSymbol.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
        return false;
    }

    return true;
  }
}
