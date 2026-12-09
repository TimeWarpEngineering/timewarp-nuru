#region Purpose
// EndpointExtractor partial: property default value extraction (symbol, metadata, constants, attribute
// display).
#endregion

#region Design
// - Defaults prefer semantic resolution (constant value or symbol reference, emitted fully qualified) over
//   raw syntax text, so a default naming a type outside the generated file's usings still resolves.
// - Properties are read through DeclaringSyntaxReferences so partial classes work. A referenced-assembly
//   property has none, or has syntax from another compilation that cannot be bound.
// - A positional record property takes its primary-constructor parameter default, counted only on the
//   constructor the generated code calls; a parameter with no default there is a required argument.
// - An enum member keeps its member form so the generated assignment stays typed; capabilities show the
//   member name.
// - A static readonly field or a property is copied as code and omitted from capabilities: its value is
//   unknown at build time.
// - Collection expressions stay as syntax so `[]` still compiles; new(), new Foo() and method calls are not a
//   capabilities default.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static PropertyDefault ExtractPropertyDefaultValueFromSymbol(IPropertySymbol property, Compilation? compilation, CancellationToken cancellationToken)
  {
    ImmutableArray<SyntaxReference> syntaxReferences = property.DeclaringSyntaxReferences;
    if (syntaxReferences.Length == 0
        || compilation?.ContainsSyntaxTree(syntaxReferences[0].SyntaxTree) == false)
    {
      return MetadataPropertyDefault(property, compilation);
    }

    Microsoft.CodeAnalysis.SyntaxNode? syntaxNode = syntaxReferences[0].GetSyntax(cancellationToken);
    if (syntaxNode is Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax parameterSyntax)
    {
      if (compilation is null)
        return default;

      SemanticModel parameterModel = compilation.GetSemanticModel(syntaxReferences[0].SyntaxTree);
      return parameterModel.GetDeclaredSymbol(parameterSyntax, cancellationToken) is IParameterSymbol declared
        ? ParameterDefault(declared, property.Type)
        : default;
    }

    if (syntaxNode is not PropertyDeclarationSyntax propertySyntax)
      return default;

    if (propertySyntax.Initializer?.Value is not { } initializerValue)
      return default;

    if (compilation is not null)
    {
      SemanticModel semanticModel = compilation.GetSemanticModel(syntaxReferences[0].SyntaxTree);
      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(initializerValue, cancellationToken);
      ISymbol? symbol = symbolInfo.Symbol;
      ITypeSymbol valueType = UnwrapNullableType(property.Type);

      if (symbol is IParameterSymbol initializerParameter)
        return ParameterDefault(initializerParameter, property.Type);

      if (ReferencesParameter(initializerValue, semanticModel, cancellationToken))
        return default;

      if (symbol is IFieldSymbol enumField && enumField.ContainingType.TypeKind == TypeKind.Enum)
      {
        return new PropertyDefault(enumField.ToDisplayString(FullyQualifiedMemberFormat), enumField.Name);
      }

      Optional<object?> constantValue = semanticModel.GetConstantValue(initializerValue, cancellationToken);
      if (constantValue.HasValue
          && constantValue.Value is not null
          && valueType.TypeKind == TypeKind.Enum
          && valueType is INamedTypeSymbol enumType)
      {
        string display = EnumDisplay(enumType, constantValue.Value);
        if (symbol is IFieldSymbol or IPropertySymbol)
          return new PropertyDefault(symbol.ToDisplayString(FullyQualifiedMemberFormat), display);

        return new PropertyDefault(FormatEnumCast(enumType, constantValue.Value), display);
      }

      if (constantValue.HasValue)
        return FormatConstantLiteral(constantValue.Value, property.Type);

      if (symbol is IFieldSymbol or IPropertySymbol)
        return new PropertyDefault(symbol.ToDisplayString(FullyQualifiedMemberFormat), null);

      if (initializerValue is CollectionExpressionSyntax
          or ArrayCreationExpressionSyntax
          or ImplicitArrayCreationExpressionSyntax)
      {
        string syntax = initializerValue.ToString();
        return new PropertyDefault(syntax, syntax);
      }

      if (initializerValue is ObjectCreationExpressionSyntax
          or ImplicitObjectCreationExpressionSyntax
          or InvocationExpressionSyntax
          || symbol is IMethodSymbol)
      {
        return new PropertyDefault(UnemittableDefaultLiteral, null);
      }
    }

    string text = initializerValue.ToString();
    return new PropertyDefault(text, text);
  }

  private static PropertyDefault MetadataPropertyDefault(IPropertySymbol property, Compilation? compilation)
  {
    if (property.ContainingType is { IsRecord: true } record)
    {
      IMethodSymbol? parameterless = compilation is null ? null : CallableParameterlessConstructor(compilation, record);
      foreach (IMethodSymbol constructor in record.InstanceConstructors)
      {
        if (parameterless is not null && !SymbolEqualityComparer.Default.Equals(constructor, parameterless))
          continue;

        if (compilation is not null && !IsAccessibleConstructor(compilation, constructor))
          continue;

        if (IsCopyConstructor(record, constructor))
          continue;

        foreach (IParameterSymbol parameter in constructor.Parameters)
        {
          if (parameter.Name == property.Name
              && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type)
              && (parameter.HasExplicitDefaultValue || parameterless is null))
          {
            return ParameterDefault(parameter, property.Type);
          }
        }
      }
    }

    return new PropertyDefault(UnemittableDefaultLiteral, DefaultValueAttributeDisplay(property));
  }

  private static string? DefaultValueAttributeDisplay(IPropertySymbol property)
  {
    foreach (AttributeData attribute in property.GetAttributes())
    {
      if (attribute.AttributeClass?.ToDisplayString() != DefaultValueAttributeFullName
          || attribute.ConstructorArguments.Length != 1)
      {
        continue;
      }

      TypedConstant argument = attribute.ConstructorArguments[0];
      if (argument.Kind != TypedConstantKind.Primitive && argument.Kind != TypedConstantKind.Enum)
        return null;

      object? value = argument.Value;
      if (value is null)
        return null;

      if (UnwrapNullableType(property.Type) is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        return EnumDisplay(enumType, value);

      return value switch
      {
        bool flag => flag ? "true" : "false",
        string text => text,
        IFormattable formattable => formattable.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString()
      };
    }

    return null;
  }

  private static PropertyDefault FormatConstantLiteral(object? value, ITypeSymbol propertyType)
  {
    switch (value)
    {
      case string text:
      {
        string quoted = SymbolDisplay.FormatLiteral(text, quote: true);
        return new PropertyDefault(quoted, quoted);
      }
      case char character:
      {
        string quoted = SymbolDisplay.FormatLiteral(character, quote: true);
        return new PropertyDefault(quoted, quoted);
      }
      case bool flag:
      {
        string text = flag ? "true" : "false";
        return new PropertyDefault(text, text);
      }
      case null:
      {
        if (propertyType.IsReferenceType && propertyType.NullableAnnotation != NullableAnnotation.Annotated)
          return new PropertyDefault(NullForgivingDefaultLiteral, null);

        if (propertyType.IsValueType && propertyType.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
          return new PropertyDefault("default", null);

        return new PropertyDefault("null", "null");
      }
      case float number:
      {
        if (float.IsNaN(number))
          return new PropertyDefault("float.NaN", "NaN");

        if (float.IsPositiveInfinity(number))
          return new PropertyDefault("float.PositiveInfinity", "Infinity");

        if (float.IsNegativeInfinity(number))
          return new PropertyDefault("float.NegativeInfinity", "-Infinity");

        string plain = number.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(FormatRealLiteral(plain, "f"), TrimRealDisplay(plain));
      }
      case double number:
      {
        if (double.IsNaN(number))
          return new PropertyDefault("double.NaN", "NaN");

        if (double.IsPositiveInfinity(number))
          return new PropertyDefault("double.PositiveInfinity", "Infinity");

        if (double.IsNegativeInfinity(number))
          return new PropertyDefault("double.NegativeInfinity", "-Infinity");

        string plain = number.ToString("R", global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(plain, TrimRealDisplay(plain));
      }
      case decimal number:
      {
        string plain = number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(FormatRealLiteral(plain, "m"), TrimRealDisplay(plain));
      }
      case uint number:
      {
        string plain = number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(plain + "u", plain);
      }
      case long number:
      {
        string plain = number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(plain + "L", plain);
      }
      case ulong number:
      {
        string plain = number.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(plain + "UL", plain);
      }
      case IFormattable formattable:
      {
        string plain = formattable.ToString(null, global::System.Globalization.CultureInfo.InvariantCulture);
        return new PropertyDefault(plain, plain);
      }
      default:
      {
        string plain = value.ToString() ?? UnemittableDefaultLiteral;
        return new PropertyDefault(plain, plain == UnemittableDefaultLiteral ? null : plain);
      }
    }
  }

  private static string TrimRealDisplay(string text)
  {
    if (text.EndsWith(".0", StringComparison.Ordinal))
      return text[..^2];

    return text;
  }

  private static ITypeSymbol UnwrapNullableType(ITypeSymbol type)
  {
    if (type is INamedTypeSymbol named
        && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        && named.TypeArguments.Length == 1)
    {
      return named.TypeArguments[0];
    }

    return type;
  }

  private static bool PropertyIsInitOnly(IPropertySymbol property) =>
    property.SetMethod is { IsInitOnly: true };
}
