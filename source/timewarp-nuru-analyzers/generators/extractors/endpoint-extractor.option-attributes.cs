#region Purpose
// EndpointExtractor partial: [Option] attribute reading, repeatability, and CLR type constraints.
#endregion

#region Design
// IsRepeated = true on a non-collection reports NURU_A004. A collection repeats from its type
// even when IsRepeated is left false. A non-nullable bool whose initializer is true is a value
// option, so absence keeps true. The property initializer applies only when the option is absent.
// FileInfo, DirectoryInfo, and IPAddress use the same constraint names TypeConversionMap converts.
// - Options are optional by default.
// - A collection property repeats from its type even when IsRepeated is false.
// - Repeated-option detection uses ITypeSymbol inspection, not substring matching, which would false-positive
//   on user types like MyApp.IListManager. string is IEnumerable<char> but is never repeated.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static bool IsTrueBoolDefault(PropertyDefault propertyDefault) =>
    propertyDefault.Code == "true"
    || (propertyDefault.Code == UnemittableDefaultLiteral && propertyDefault.Display == "true");

  private static OptionDefinition ExtractOptionFromAttribute
  (
    IPropertySymbol propertySymbol,
    AttributeData attributeData,
    int position,
    Compilation? compilation,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder,
    CancellationToken cancellationToken
  )
  {
    string longForm = propertySymbol.Name.ToLowerInvariant();
    string? shortForm = null;
    string? description = null;
    bool isOptional = true;
    bool? repeatedArgument = null;

    if (attributeData.ConstructorArguments.Length > 0 && attributeData.ConstructorArguments[0].Value is string ctorLongForm)
      longForm = ctorLongForm.TrimStart('-');

    if (attributeData.ConstructorArguments.Length > 1 && attributeData.ConstructorArguments[1].Value is string ctorShortForm)
      shortForm = ctorShortForm.TrimStart('-');

    foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
    {
      switch (namedArgumentKeyValuePair.Key)
      {
        case "LongName":
          longForm = (namedArgumentKeyValuePair.Value.Value as string)?.TrimStart('-') ?? longForm;
          break;
        case "ShortName":
          shortForm = (namedArgumentKeyValuePair.Value.Value as string)?.TrimStart('-');
          break;
        case "Description":
          description = namedArgumentKeyValuePair.Value.Value as string;
          break;
        case "IsRequired":
          isOptional = namedArgumentKeyValuePair.Value.Value is not true;
          break;
        case "IsRepeated":
          repeatedArgument = namedArgumentKeyValuePair.Value.Value is true;
          break;
      }
    }

    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    bool isRepeated = IsRepeatedOptionType(propertySymbol.Type);
    if (repeatedArgument is true && !isRepeated)
    {
      diagnosticsBuilder.Add(Diagnostic.Create(
        DiagnosticDescriptors.ScalarOptionIsRepeatedDiagnosticDescriptor,
        propertySymbol.Locations.FirstOrDefault() ?? Location.None,
        longForm,
        propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
    }

    PropertyDefault propertyDefault = ExtractPropertyDefaultValueFromSymbol(propertySymbol, compilation, cancellationToken);
    bool isBool = typeName is "bool" or "global::System.Boolean";
    bool isFlag = isBool && !IsTrueBoolDefault(propertyDefault);

    return new OptionDefinition(
      Position: position,
      LongForm: longForm,
      ShortForm: shortForm,
      ParameterName: isFlag ? null : propertySymbol.Name.ToLowerInvariant(),
      TypeConstraint: isFlag ? null : GetTypeConstraintFromClrType(typeName),
      Description: description,
      ExpectsValue: !isFlag,
      IsOptional: isOptional,
      IsRepeated: isRepeated,
      ParameterIsOptional: propertySymbol.NullableAnnotation == NullableAnnotation.Annotated,
      ResolvedClrTypeName: typeName,
      DefaultValueLiteral: propertyDefault.Code,
      IsInitOnly: PropertyIsInitOnly(propertySymbol),
      CapabilityDefaultValue: propertyDefault.Display,
      IsRequiredMember: propertySymbol.IsRequired);
  }

  private static bool IsRepeatedOptionType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol.SpecialType == SpecialType.System_String)
      return false;

    if (typeSymbol.TypeKind == TypeKind.Array)
      return true;

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
      return false;

    if (HandlerExtractor.IsCollectionInterface(namedTypeSymbol))
      return true;

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in namedTypeSymbol.AllInterfaces)
    {
      if (HandlerExtractor.IsCollectionInterface(interfaceNamedTypeSymbol))
        return true;
    }

    return false;
  }

  private static string? GetTypeConstraintFromClrType(string clrTypeName)
  {
    if (clrTypeName.EndsWith('?', StringComparison.Ordinal))
    {
      string baseType = clrTypeName[..^1];
      string? baseConstraint = GetTypeConstraintFromClrType(baseType);
      return baseConstraint is not null ? $"{baseConstraint}?" : null;
    }

    if (clrTypeName.Contains("System.Nullable<", StringComparison.Ordinal))
    {
      int start = clrTypeName.IndexOf('<', StringComparison.Ordinal) + 1;
      int end = clrTypeName.LastIndexOf('>', StringComparison.Ordinal);
      if (start > 0 && end > start)
      {
        string innerType = clrTypeName[start..end];
        string? baseConstraint = GetTypeConstraintFromClrType(innerType);
        return baseConstraint is not null ? $"{baseConstraint}?" : null;
      }
    }

    string? constraint = TypeConversionMap.GetConstraint(clrTypeName);
    return constraint == "string" ? null : constraint;
  }
}
