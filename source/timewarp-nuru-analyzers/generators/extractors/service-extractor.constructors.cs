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
  internal static ImmutableArray<string> GetConstructorDependencyTypes(INamedTypeSymbol implementationType)
    => ExtractConstructorDependencies(implementationType);

  private static ImmutableArray<string> ExtractConstructorDependencies(INamedTypeSymbol implementationType)
  {
    IMethodSymbol? constructor = FindBestConstructor(implementationType);

    if (constructor is null || constructor.Parameters.Length == 0)
      return [];

    return [.. constructor.Parameters
      .Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))];
  }

  internal static ImmutableArray<ConstructorParameter> GetConstructorParameters(INamedTypeSymbol implementationType)
    => ExtractConstructorParameters(implementationType);

  private static ImmutableArray<ConstructorParameter> ExtractConstructorParameters(INamedTypeSymbol implementationType)
  {
    IMethodSymbol? constructor = FindBestConstructor(implementationType);

    if (constructor is null || constructor.Parameters.Length == 0)
      return [];

    ImmutableArray<ConstructorParameter>.Builder parameters = ImmutableArray.CreateBuilder<ConstructorParameter>();

    foreach (IParameterSymbol param in constructor.Parameters)
    {
      string typeName = param.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      bool hasDefaultValue = param.HasExplicitDefaultValue;
      string? defaultValue = null;

      if (hasDefaultValue)
      {
        defaultValue = GetDefaultValueExpression(param);
      }

      parameters.Add(new ConstructorParameter(
        ParameterName: param.Name,
        TypeName: typeName,
        HasDefaultValue: hasDefaultValue,
        DefaultValue: defaultValue));
    }

    return parameters.ToImmutable();
  }

  private static IMethodSymbol? FindBestConstructor(INamedTypeSymbol implementationType)
  {
    return implementationType.InstanceConstructors
      .Where(c => c.DeclaredAccessibility == Accessibility.Public && !c.IsImplicitlyDeclared)
      .OrderByDescending(c => c.Parameters.Length)
      .FirstOrDefault();
  }

  private static string? GetDefaultValueExpression(IParameterSymbol param)
  {
    if (!param.HasExplicitDefaultValue)
      return null;

    object? defaultValue = param.ExplicitDefaultValue;
    if (defaultValue is null)
      return "null";

    ITypeSymbol valueType = UnwrapNullable(param.Type);
    if (valueType.TypeKind == TypeKind.Enum && valueType is INamedTypeSymbol enumType)
      return FormatEnumDefault(enumType, defaultValue);

    return FormatPrimitiveDefault(defaultValue);
  }

  private static ITypeSymbol UnwrapNullable(ITypeSymbol type)
  {
    if (type is INamedTypeSymbol named
        && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        && named.TypeArguments.Length == 1)
    {
      return named.TypeArguments[0];
    }

    return type;
  }

  private static string FormatEnumDefault(INamedTypeSymbol enumType, object defaultValue)
  {
    foreach (IFieldSymbol field in enumType.GetMembers().OfType<IFieldSymbol>())
    {
      if (field.HasConstantValue
          && field.ConstantValue is not null
          && EnumConstantEquals(field.ConstantValue, defaultValue))
      {
        return field.ToDisplayString(FullyQualifiedMemberFormat);
      }
    }

    string typeName = enumType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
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
    if (value is Enum enumValue)
    {
      value = Convert.ChangeType(
        enumValue,
        Enum.GetUnderlyingType(enumValue.GetType()),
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
