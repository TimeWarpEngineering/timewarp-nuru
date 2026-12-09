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
// - The string list of built-in route-bindable types must stay in sync with
//   TypeConversionMap.GetClrTypeName().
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

  internal static bool IsEnumBindableType(ITypeSymbol type)
  {
    if (type is INamedTypeSymbol nullableType &&
        nullableType.ConstructedFrom.SpecialType == SpecialType.System_Nullable_T &&
        nullableType.TypeArguments.Length == 1)
    {
      type = nullableType.TypeArguments[0];
    }

    if (type.TypeKind == TypeKind.Enum)
      return true;

    if (type is IArrayTypeSymbol arrayType)
      return IsEnumBindableType(arrayType.ElementType);

    if (type is INamedTypeSymbol namedType &&
        IsCollectionInterface(namedType) &&
        namedType.TypeArguments.Length == 1)
    {
      return IsEnumBindableType(namedType.TypeArguments[0]);
    }

    return false;
  }

  private static bool IsServiceType(ITypeSymbol type)
  {
    if (IsBuiltInRouteBindableType(type))
      return false;

    if (type is INamedTypeSymbol namedCollection &&
        IsCollectionInterface(namedCollection) &&
        namedCollection.TypeArguments.Length == 1)
    {
      return IsServiceType(namedCollection.TypeArguments[0]);
    }

    string? namespaceName = type.ContainingNamespace?.ToDisplayString();
    if (namespaceName?.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) == true)
      return true;

    if (IsLoggerOrServiceProvider(type))
      return true;

    foreach (INamedTypeSymbol iface in type.AllInterfaces)
    {
      if (IsLoggerOrServiceProvider(iface))
        return true;
    }

    return type.TypeKind == TypeKind.Interface;
  }

  private static bool IsCollectionInterface(INamedTypeSymbol type)
  {
    if (type.TypeKind != TypeKind.Interface)
      return false;

    if (type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
      return true;

    if (type.OriginalDefinition.ContainingNamespace?.ToDisplayString() != "System.Collections.Generic")
      return false;

    return type.OriginalDefinition.Name is "IList" or "ICollection";
  }

  private static bool IsLoggerOrServiceProvider(ITypeSymbol type)
  {
    if (type is not INamedTypeSymbol namedType)
      return false;

    INamedTypeSymbol original = namedType.OriginalDefinition;
    return original.Name switch
    {
      "ILogger" => original.ContainingNamespace?.ToDisplayString() == "Microsoft.Extensions.Logging",
      "IServiceProvider" => original.ContainingNamespace?.ToDisplayString() == "System",
      _ => false
    };
  }

  private static bool IsServiceType(string typeName)
  {
    if (IsBuiltInRouteBindableType(typeName))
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

  private static bool IsBuiltInRouteBindableType(ITypeSymbol type)
  {
    switch (type.SpecialType)
    {
      case SpecialType.System_Int32:
      case SpecialType.System_Int64:
      case SpecialType.System_Int16:
      case SpecialType.System_Byte:
      case SpecialType.System_SByte:
      case SpecialType.System_UInt16:
      case SpecialType.System_UInt32:
      case SpecialType.System_UInt64:
      case SpecialType.System_Single:
      case SpecialType.System_Double:
      case SpecialType.System_Decimal:
      case SpecialType.System_Boolean:
      case SpecialType.System_Char:
      case SpecialType.System_String:
        return true;
    }

    string fullyQualifiedName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    return IsBuiltInRouteBindableType(fullyQualifiedName);
  }

  private static bool IsBuiltInRouteBindableType(string typeName)
  {
    return typeName switch
    {
      "global::System.Int32" or "int" => true,
      "global::System.Int64" or "long" => true,
      "global::System.Int16" or "short" => true,
      "global::System.Byte" or "byte" => true,
      "global::System.SByte" or "sbyte" => true,
      "global::System.UInt16" or "ushort" => true,
      "global::System.UInt32" or "uint" => true,
      "global::System.UInt64" or "ulong" => true,
      "global::System.Single" or "float" => true,
      "global::System.Double" or "double" => true,
      "global::System.Decimal" or "decimal" => true,
      "global::System.Boolean" or "bool" => true,
      "global::System.Char" or "char" => true,
      "global::System.String" or "string" => true,

      "global::System.Guid" => true,
      "global::System.DateTime" => true,
      "global::System.DateTimeOffset" => true,
      "global::System.TimeSpan" => true,
      "global::System.DateOnly" => true,
      "global::System.TimeOnly" => true,

      "global::System.Uri" => true,
      "global::System.Version" => true,
      "global::System.IO.FileInfo" => true,
      "global::System.IO.DirectoryInfo" => true,
      "global::System.Net.IPAddress" => true,

      _ => false
    };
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
      "int" => "global::System.Int32",
      "long" => "global::System.Int64",
      "short" => "global::System.Int16",
      "byte" => "global::System.Byte",
      "float" => "global::System.Single",
      "double" => "global::System.Double",
      "decimal" => "global::System.Decimal",
      "bool" => "global::System.Boolean",
      "char" => "global::System.Char",
      "string" => "global::System.String",
      "object" => "global::System.Object",
      "void" => "void",
      _ when typeName.StartsWith("global::", StringComparison.Ordinal) => typeName,
      _ => $"global::{typeName}"
    };
  }
}
