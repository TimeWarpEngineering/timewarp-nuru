#region Purpose
// ServiceExtractor partial: constructor selection, dependencies and parameter default value formatting.
#endregion

#region Design
// - Constructor selection mirrors MS DI: among public non-static constructors, the one with the most
//   parameters wins.
// - Enum defaults emit `global::Namespace.Enum.Member`, or a cast of the underlying literal when the constant
//   is not one named member. Roslyn boxes an enum default as its underlying integral value, so compare bits.
// - FormatPrimitive omits the F/M/U/L/UL suffixes and non-finite names that the expression needs to compile
//   as the parameter type, so they are added; string and char use FormatLiteral.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class ServiceExtractor
{
  internal static ImmutableArray<string> GetConstructorDependencyTypes(INamedTypeSymbol implementationNamedTypeSymbol)
    => ExtractConstructorDependencies(implementationNamedTypeSymbol);

  private static ImmutableArray<string> ExtractConstructorDependencies(INamedTypeSymbol implementationNamedTypeSymbol)
  {
    IMethodSymbol? constructorMethodSymbol = FindBestConstructor(implementationNamedTypeSymbol);

    if (constructorMethodSymbol is null || constructorMethodSymbol.Parameters.Length == 0)
      return [];

    return [.. constructorMethodSymbol.Parameters
      .Select(parameterSymbol => parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))];
  }

  internal static ImmutableArray<ConstructorParameter> GetConstructorParameters(INamedTypeSymbol implementationNamedTypeSymbol)
    => ExtractConstructorParameters(implementationNamedTypeSymbol);

  private static ImmutableArray<ConstructorParameter> ExtractConstructorParameters(INamedTypeSymbol implementationNamedTypeSymbol)
  {
    IMethodSymbol? constructorMethodSymbol = FindBestConstructor(implementationNamedTypeSymbol);

    if (constructorMethodSymbol is null || constructorMethodSymbol.Parameters.Length == 0)
      return [];

    ImmutableArray<ConstructorParameter>.Builder parametersBuilder = ImmutableArray.CreateBuilder<ConstructorParameter>();

    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      string typeName = parameterSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      bool hasDefaultValue = parameterSymbol.HasExplicitDefaultValue;
      string? defaultValue = null;

      if (hasDefaultValue)
      {
        defaultValue = GetDefaultValueExpression(parameterSymbol);
      }

      parametersBuilder.Add(new ConstructorParameter(
        ParameterName: parameterSymbol.Name,
        TypeName: typeName,
        HasDefaultValue: hasDefaultValue,
        DefaultValue: defaultValue));
    }

    return parametersBuilder.ToImmutable();
  }

  private static IMethodSymbol? FindBestConstructor(INamedTypeSymbol implementationNamedTypeSymbol)
  {
    return implementationNamedTypeSymbol.InstanceConstructors
      .Where(methodSymbol => methodSymbol.DeclaredAccessibility == Accessibility.Public && !methodSymbol.IsImplicitlyDeclared)
      .OrderByDescending(methodSymbol => methodSymbol.Parameters.Length)
      .FirstOrDefault();
  }

  private static string? GetDefaultValueExpression(IParameterSymbol parameterSymbol)
  {
    if (!parameterSymbol.HasExplicitDefaultValue)
      return null;

    object? defaultValue = parameterSymbol.ExplicitDefaultValue;
    if (defaultValue is null)
      return "null";

    ITypeSymbol valueTypeSymbol = UnwrapNullable(parameterSymbol.Type);
    if (valueTypeSymbol.TypeKind == TypeKind.Enum && valueTypeSymbol is INamedTypeSymbol enumNamedTypeSymbol)
      return FormatEnumDefault(enumNamedTypeSymbol, defaultValue);

    return FormatPrimitiveDefault(defaultValue);
  }

  private static ITypeSymbol UnwrapNullable(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol namedTypeSymbol
        && namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        && namedTypeSymbol.TypeArguments.Length == 1)
    {
      return namedTypeSymbol.TypeArguments[0];
    }

    return typeSymbol;
  }

  private static string FormatEnumDefault(INamedTypeSymbol enumNamedTypeSymbol, object defaultValue)
  {
    foreach (IFieldSymbol fieldSymbol in enumNamedTypeSymbol.GetMembers().OfType<IFieldSymbol>())
    {
      if (fieldSymbol.HasConstantValue
          && fieldSymbol.ConstantValue is not null
          && EnumConstantEquals(fieldSymbol.ConstantValue, defaultValue))
      {
        return fieldSymbol.ToDisplayString(FullyQualifiedMemberSymbolDisplayFormat);
      }
    }

    string typeName = enumNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string literal = FormatPrimitiveDefault(defaultValue);
    return $"({typeName}){literal}";
  }

  private static bool EnumConstantEquals(object fieldValue, object defaultValue)
  {
    if (fieldValue.Equals(defaultValue))
      return true;

    return TryIntegralBits(fieldValue, out ulong fieldBits)
      && TryIntegralBits(defaultValue, out ulong defaultBits)
      && fieldBits == defaultBits;
  }

  private static bool TryIntegralBits(object value, out ulong bits)
  {
    if (value is Enum valueEnum)
    {
      value = Convert.ChangeType(
        valueEnum,
        Enum.GetUnderlyingType(valueEnum.GetType()),
        CultureInfo.InvariantCulture);
    }

    switch (value)
    {
      case byte v:
        bits = v;
        return true;
      case sbyte v:
        bits = unchecked((ulong)v);
        return true;
      case short v:
        bits = unchecked((ulong)v);
        return true;
      case ushort v:
        bits = v;
        return true;
      case int v:
        bits = unchecked((ulong)v);
        return true;
      case uint v:
        bits = v;
        return true;
      case long v:
        bits = unchecked((ulong)v);
        return true;
      case ulong v:
        bits = v;
        return true;
      default:
        bits = 0;
        return false;
    }
  }

  private static string FormatPrimitiveDefault(object defaultValue)
  {
    switch (defaultValue)
    {
      case string s:
        return SymbolDisplay.FormatLiteral(s, quote: true);
      case char c:
        return SymbolDisplay.FormatLiteral(c, quote: true);
      case float f when float.IsNaN(f):
        return "float.NaN";
      case float f when float.IsPositiveInfinity(f):
        return "float.PositiveInfinity";
      case float f when float.IsNegativeInfinity(f):
        return "float.NegativeInfinity";
      case double d when double.IsNaN(d):
        return "double.NaN";
      case double d when double.IsPositiveInfinity(d):
        return "double.PositiveInfinity";
      case double d when double.IsNegativeInfinity(d):
        return "double.NegativeInfinity";
    }

    string? literal = SymbolDisplay.FormatPrimitive(defaultValue, quoteStrings: true, useHexadecimalNumbers: false);
    if (literal is null)
      return "default";

    return defaultValue switch
    {
      float => literal + "F",
      decimal => literal + "M",
      uint => literal + "U",
      long => literal + "L",
      ulong => literal + "UL",
      _ => literal
    };
  }
}
