#region Purpose
// Type classification helpers: service, collection and route-bindable types (HandlerExtractor partial).
#endregion

#region Design
// - IsServiceType(ITypeSymbol) is preferred wherever a symbol is available; the string overload is only the
//   fallback for syntax-only lambda paths on partial or uncompilable code.
// - Built-in route-bindable types (IPAddress, IList<T>, primitives, Guid, DateTime, Uri) are never services
//   even when they are interfaces or start with `I`.
// - A collection interface binds from the route unless its element type is itself service-like
//   (IEnumerable<IGreeter> is DI, IEnumerable<MyEnum> is not).
// - Known service namespaces and ILogger/IServiceProvider are matched by symbol namespace and
//   OriginalDefinition, not string prefixes or Contains.
// - Any other interface is treated as a user-defined service.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class HandlerExtractor
{
  private static bool IsCancellationTokenType(string typeName)
  {
    return typeName == "global::System.Threading.CancellationToken" ||
           typeName == "CancellationToken" ||
           typeName == "System.Threading.CancellationToken";
  }

  internal static bool IsEnumBindableType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol nullableNamedTypeSymbol &&
        nullableNamedTypeSymbol.ConstructedFrom.SpecialType == SpecialType.System_Nullable_T &&
        nullableNamedTypeSymbol.TypeArguments.Length == 1)
    {
      typeSymbol = nullableNamedTypeSymbol.TypeArguments[0];
    }

    if (typeSymbol.TypeKind == TypeKind.Enum)
      return true;

    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
      return IsEnumBindableType(arrayTypeSymbol.ElementType);

    if (typeSymbol is INamedTypeSymbol namedTypeSymbol &&
        IsCollectionInterface(namedTypeSymbol) &&
        namedTypeSymbol.TypeArguments.Length == 1)
    {
      return IsEnumBindableType(namedTypeSymbol.TypeArguments[0]);
    }

    return false;
  }

  private static bool IsServiceType(ITypeSymbol typeSymbol)
  {
    if (TypeConversionMap.IsBindable(typeSymbol))
      return false;

    if (typeSymbol is INamedTypeSymbol collectionNamedTypeSymbol &&
        IsCollectionInterface(collectionNamedTypeSymbol) &&
        collectionNamedTypeSymbol.TypeArguments.Length == 1)
    {
      return IsServiceType(collectionNamedTypeSymbol.TypeArguments[0]);
    }

    string? namespaceName = typeSymbol.ContainingNamespace?.ToDisplayString();
    if (namespaceName?.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) == true)
      return true;

    if (IsLoggerOrServiceProvider(typeSymbol))
      return true;

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in typeSymbol.AllInterfaces)
    {
      if (IsLoggerOrServiceProvider(interfaceNamedTypeSymbol))
        return true;
    }

    return typeSymbol.TypeKind == TypeKind.Interface;
  }

  internal static bool IsCollectionInterface(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.TypeKind != TypeKind.Interface)
      return false;

    if (namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
      return true;

    if (namedTypeSymbol.OriginalDefinition.ContainingNamespace?.ToDisplayString() != "System.Collections.Generic")
      return false;

    return namedTypeSymbol.OriginalDefinition.Name is "IList" or "ICollection";
  }

  private static bool IsLoggerOrServiceProvider(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
      return false;

    INamedTypeSymbol originalNamedTypeSymbol = namedTypeSymbol.OriginalDefinition;
    return originalNamedTypeSymbol.Name switch
    {
      "ILogger" => originalNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Logging",
      "IServiceProvider" => originalNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == "System",
      _ => false
    };
  }

  private static bool IsServiceType(string typeName)
  {
    if (TypeConversionMap.GetConstraint(typeName) is not null)
      return false;

    if (typeName.StartsWith("global::Microsoft.Extensions.", StringComparison.Ordinal))
      return true;

    if (typeName.Contains("ILogger", StringComparison.Ordinal))
      return true;

    if (typeName.Contains("IServiceProvider", StringComparison.Ordinal))
      return true;

    string shortName = GetShortTypeName(typeName);
    if (shortName.Length >= 2 && shortName[0] == 'I' && char.IsUpper(shortName[1]))
      return true;

    return false;
  }

  private static string GetShortTypeName(string typeName)
  {
    if (typeName.StartsWith("global::", StringComparison.Ordinal))
      typeName = typeName[8..];

    int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
    return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName switch
    {
      _ when TypeConversionMap.GetConstraint(typeName) == typeName => TypeConversionMap.GetClrTypeName(typeName)!,
      "object" => "global::System.Object",
      "void" => "void",
      _ when typeName.StartsWith("global::", StringComparison.Ordinal) => typeName,
      _ => $"global::{typeName}"
    };
  }
}
