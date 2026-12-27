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
  private static PropertyDefault ExtractPropertyDefaultValueFromSymbol(IPropertySymbol propertySymbol, Compilation? compilation, CancellationToken cancellationToken)
  {
    ImmutableArray<SyntaxReference> syntaxReferences = propertySymbol.DeclaringSyntaxReferences;
    if (syntaxReferences.Length == 0
        || compilation?.ContainsSyntaxTree(syntaxReferences[0].SyntaxTree) == false)
    {
      return MetadataPropertyDefault(propertySymbol, compilation);
    }

    Microsoft.CodeAnalysis.SyntaxNode? syntaxNode = syntaxReferences[0].GetSyntax(cancellationToken);
    if (syntaxNode is Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax parameterSyntax)
    {
      if (compilation is null)
        return default;

      SemanticModel parameterSemanticModel = compilation.GetSemanticModel(syntaxReferences[0].SyntaxTree);
      return parameterSemanticModel.GetDeclaredSymbol(parameterSyntax, cancellationToken) is IParameterSymbol declaredParameterSymbol
        ? ParameterDefault(declaredParameterSymbol, propertySymbol.Type)
        : default;
    }

    if (syntaxNode is not PropertyDeclarationSyntax propertyDeclarationSyntax)
      return default;

    if (propertyDeclarationSyntax.Initializer?.Value is not { } initializerValueExpressionSyntax)
      return default;

    if (compilation is not null)
    {
      SemanticModel semanticModel = compilation.GetSemanticModel(syntaxReferences[0].SyntaxTree);
      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(initializerValueExpressionSyntax, cancellationToken);
      ISymbol? symbol = symbolInfo.Symbol;
      ITypeSymbol valueTypeSymbol = UnwrapNullableType(propertySymbol.Type);

      if (symbol is IParameterSymbol initializerParameterSymbol)
        return ParameterDefault(initializerParameterSymbol, propertySymbol.Type);

      if (ReferencesParameter(initializerValueExpressionSyntax, semanticModel, cancellationToken))
        return default;

      if (symbol is IFieldSymbol enumFieldSymbol && enumFieldSymbol.ContainingType.TypeKind == TypeKind.Enum)
      {
        return new PropertyDefault(enumFieldSymbol.ToDisplayString(FullyQualifiedMemberSymbolDisplayFormat), enumFieldSymbol.Name);
      }

      Optional<object?> constantValueOptional = semanticModel.GetConstantValue(initializerValueExpressionSyntax, cancellationToken);
      if (constantValueOptional.HasValue
          && constantValueOptional.Value is not null
          && valueTypeSymbol.TypeKind == TypeKind.Enum
          && valueTypeSymbol is INamedTypeSymbol enumNamedTypeSymbol)
      {
        string display = EnumDisplay(enumNamedTypeSymbol, constantValueOptional.Value);
        if (symbol is IFieldSymbol or IPropertySymbol)
          return new PropertyDefault(symbol.ToDisplayString(FullyQualifiedMemberSymbolDisplayFormat), display);

        return new PropertyDefault(FormatEnumCast(enumNamedTypeSymbol, constantValueOptional.Value), display);
      }

      if (constantValueOptional.HasValue)
        return FormatConstantLiteral(constantValueOptional.Value, propertySymbol.Type);

      if (symbol is IFieldSymbol or IPropertySymbol)
        return new PropertyDefault(symbol.ToDisplayString(FullyQualifiedMemberSymbolDisplayFormat), null);

      if (initializerValueExpressionSyntax is CollectionExpressionSyntax
          or ArrayCreationExpressionSyntax
          or ImplicitArrayCreationExpressionSyntax)
      {
        return QualifiedDefault(initializerValueExpressionSyntax, semanticModel, cancellationToken);
      }

      if (initializerValueExpressionSyntax is ObjectCreationExpressionSyntax
          or ImplicitObjectCreationExpressionSyntax
          or InvocationExpressionSyntax
          || symbol is IMethodSymbol)
      {
        return new PropertyDefault(UnemittableDefaultLiteral, null);
      }

      return QualifiedDefault(initializerValueExpressionSyntax, semanticModel, cancellationToken);
    }

    return new PropertyDefault(UnemittableDefaultLiteral, initializerValueExpressionSyntax.ToString());
  }

  private static PropertyDefault QualifiedDefault(ExpressionSyntax expressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    string literal = LambdaBodyQualifier.Qualify(expressionSyntax, semanticModel, cancellationToken).Trim();
    return new PropertyDefault(literal, expressionSyntax.ToString());
  }

  private static PropertyDefault MetadataPropertyDefault(IPropertySymbol propertySymbol, Compilation? compilation)
  {
    if (propertySymbol.ContainingType is { IsRecord: true } recordNamedTypeSymbol)
    {
      IMethodSymbol? parameterlessMethodSymbol = compilation is null ? null : CallableParameterlessConstructor(compilation, recordNamedTypeSymbol);
      foreach (IMethodSymbol constructorMethodSymbol in recordNamedTypeSymbol.InstanceConstructors)
      {
        if (parameterlessMethodSymbol is not null && !SymbolEqualityComparer.Default.Equals(constructorMethodSymbol, parameterlessMethodSymbol))
          continue;

        if (compilation is not null && !IsAccessibleConstructor(compilation, constructorMethodSymbol))
          continue;

        if (IsCopyConstructor(recordNamedTypeSymbol, constructorMethodSymbol))
          continue;

        foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
        {
          if (parameterSymbol.Name == propertySymbol.Name
              && SymbolEqualityComparer.Default.Equals(parameterSymbol.Type, propertySymbol.Type)
              && (parameterSymbol.HasExplicitDefaultValue || parameterlessMethodSymbol is null))
          {
            return ParameterDefault(parameterSymbol, propertySymbol.Type);
          }
        }
      }
    }

    return new PropertyDefault(UnemittableDefaultLiteral, DefaultValueAttributeDisplay(propertySymbol));
  }

  private static string? DefaultValueAttributeDisplay(IPropertySymbol propertySymbol)
  {
    foreach (AttributeData attributeData in propertySymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() != DefaultValueAttributeFullName
          || attributeData.ConstructorArguments.Length != 1)
      {
        continue;
      }

      TypedConstant argumentTypedConstant = attributeData.ConstructorArguments[0];
      if (argumentTypedConstant.Kind != TypedConstantKind.Primitive && argumentTypedConstant.Kind != TypedConstantKind.Enum)
        return null;

      object? value = argumentTypedConstant.Value;
      if (value is null)
        return null;

      if (UnwrapNullableType(propertySymbol.Type) is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumNamedTypeSymbol)
        return EnumDisplay(enumNamedTypeSymbol, value);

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

  private static PropertyDefault FormatConstantLiteral(object? value, ITypeSymbol propertyTypeSymbol)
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
        if (propertyTypeSymbol.IsReferenceType && propertyTypeSymbol.NullableAnnotation != NullableAnnotation.Annotated)
          return new PropertyDefault(NullForgivingDefaultLiteral, null);

        if (propertyTypeSymbol.IsValueType && propertyTypeSymbol.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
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

  private static ITypeSymbol UnwrapNullableType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol namedTypeSymbol
        && namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
        && namedTypeSymbol.TypeArguments.Length == 1)
    {
      return namedTypeSymbol.TypeArguments[0];
    }

    return typeSymbol;
  }

  private static bool PropertyIsInitOnly(IPropertySymbol propertySymbol) =>
    propertySymbol.SetMethod is { IsInitOnly: true };
}
