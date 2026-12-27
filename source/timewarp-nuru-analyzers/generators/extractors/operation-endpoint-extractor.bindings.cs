#region Purpose
// Property binding derivation for [Operation] endpoints (EndpointExtractor partial).
#endregion

#region Design
// - Bind the extracted segment directly so defaults, option names and types are resolved once.
// - A referenced-assembly bool documented [DefaultValue(true)] cannot be a flag either; its compiled
//   initializer still runs when the caller omits it.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static PropertySegment BindProperty(IPropertySymbol propertySymbol, SegmentDefinition segmentDefinition)
  {
    if (propertySymbol.SetMethod is null)
      return new(segmentDefinition, null);

    string name = propertySymbol.Name;
    ParameterBinding parameterBinding = segmentDefinition switch
    {
      ParameterDefinition { IsCatchAll: true } parameterDefinition =>
        ParameterBinding.FromCatchAll(name, parameterDefinition.ResolvedClrTypeName!, parameterDefinition.Name),
      ParameterDefinition parameterDefinition =>
        ParameterBinding.FromParameter(name, parameterDefinition.ResolvedClrTypeName!, parameterDefinition.Name, parameterDefinition.IsOptional,
          requiresConversion: parameterDefinition.ResolvedClrTypeName != "global::System.String"),
      OptionDefinition { IsFlag: true } optionDefinition =>
        ParameterBinding.FromFlag(name, optionDefinition.LongForm!),
      OptionDefinition optionDefinition =>
        ParameterBinding.FromOption(name, optionDefinition.ResolvedClrTypeName!, optionDefinition.LongForm!, optionDefinition.IsOptional,
          isArray: optionDefinition.IsRepeated,
          requiresConversion: optionDefinition.ResolvedClrTypeName != "global::System.String",
          isEnumType: HandlerExtractor.IsEnumBindableType(propertySymbol.Type)),
      _ => throw new InvalidOperationException("A property must be a parameter or option.")
    };
    return new(segmentDefinition, parameterBinding);
  }

  private static HandlerDefinition CreateMediatorHandler(
    INamedTypeSymbol classNamedTypeSymbol,
    ImmutableArray<ParameterBinding> bindings,
    bool handlerVisible,
    Compilation compilation,
    EquatableArray<string> constructorArgumentsEquatableArray = default)
  {
    string commandTypeName = classNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    HandlerReturnType handlerReturnType = InferReturnTypeFromInterfaces(classNamedTypeSymbol);
    ResponseShape responseShape = DescribeResponse(compilation, classNamedTypeSymbol);

    return HandlerDefinition.ForMediator(
      commandTypeName: commandTypeName,
      propertyBindingsEquatableArray: bindings,
      handlerReturnType: handlerReturnType,
      handlerVisible: handlerVisible,
      handlerInterfaceName: responseShape.HandlerInterfaceName,
      returnsProblemPair: responseShape.ReturnsProblemPair,
      successTypeName: responseShape.SuccessTypeName,
      rendererTypeName: responseShape.RendererTypeName,
      constructorArgumentsEquatableArray: constructorArgumentsEquatableArray,
      problemRendererTypeName: responseShape.ProblemRendererTypeName,
      successResultValueKind: responseShape.SuccessResultValueKind);
  }

  private static bool HasNuruRouteGroup(INamedTypeSymbol namedTypeSymbol)
  {
    foreach (AttributeData attributeData in namedTypeSymbol.GetAttributes())
    {
      if (IsMetadataAttribute(attributeData, NuruRouteGroupAttributeMetadataName))
        return true;
    }

    return false;
  }

  private static OptionDefinition? TryDeriveSegment(
    IPropertySymbol propertySymbol,
    int position,
    Compilation? compilation,
    CancellationToken cancellationToken)
  {
    if (!IsDerivableProperty(propertySymbol) || HasCliMemberAttribute(propertySymbol))
      return null;

    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string? description = DescriptionFromAttribute(propertySymbol);
    PropertyDefault propertyDefault = ExtractPropertyDefaultValueFromSymbol(propertySymbol, compilation, cancellationToken);
    string? defaultLiteral = propertyDefault.Code;
    bool initOnly = PropertyIsInitOnly(propertySymbol);
    bool nullable = propertySymbol.NullableAnnotation == NullableAnnotation.Annotated;
    bool contractRequired = propertySymbol.IsRequired || (!nullable && defaultLiteral is null);
    bool isBool = propertySymbol.Type.SpecialType == SpecialType.System_Boolean;
    bool isNullableBool = IsNullableOf(propertySymbol.Type, SpecialType.System_Boolean);
    bool json = IsJsonMember(propertySymbol.Type);

    if (json)
    {
      return new OptionDefinition(
        Position: position,
        LongForm: propertySymbol.Name,
        ShortForm: null,
        ParameterName: propertySymbol.Name.ToLowerInvariant(),
        TypeConstraint: null,
        Description: description,
        ExpectsValue: true,
        IsOptional: true,
        IsRepeated: false,
        ParameterIsOptional: nullable,
        ResolvedClrTypeName: typeName,
        DefaultValueLiteral: defaultLiteral,
        IsJsonValue: true,
        CapabilityRequired: contractRequired,
        CapabilityType: JsonCapabilityType(propertySymbol.Type),
        IsInitOnly: initOnly,
        CapabilityDefaultValue: propertyDefault.Display,
        IsRequiredMember: propertySymbol.IsRequired,
        JsonStringTypesEquatableArray: FindJsonStringTypes(propertySymbol.Type));
    }

    if (isBool && defaultLiteral == "true")
    {
      return BoolValueOption(propertySymbol, position, description, new PropertyDefault("true", "true"), isOptional: true, parameterIsOptional: false);
    }

    if (isBool && defaultLiteral == UnemittableDefaultLiteral && propertyDefault.Display == "true")
    {
      return BoolValueOption(propertySymbol, position, description, propertyDefault, isOptional: true, parameterIsOptional: false);
    }

    if (isBool && defaultLiteral is null && contractRequired)
    {
      return BoolValueOption(propertySymbol, position, description, default, isOptional: false, parameterIsOptional: false);
    }

    if (isNullableBool)
    {
      return new OptionDefinition(
        Position: position,
        LongForm: propertySymbol.Name,
        ShortForm: null,
        ParameterName: propertySymbol.Name.ToLowerInvariant(),
        TypeConstraint: "bool?",
        Description: description,
        ExpectsValue: true,
        IsOptional: true,
        IsRepeated: false,
        ParameterIsOptional: true,
        ResolvedClrTypeName: typeName,
        DefaultValueLiteral: defaultLiteral,
        CapabilityRequired: false,
        IsInitOnly: initOnly,
        CapabilityDefaultValue: propertyDefault.Display,
        IsRequiredMember: propertySymbol.IsRequired);
    }

    if (isBool)
    {
      string? flagDisplay = defaultLiteral == UnemittableDefaultLiteral
        ? propertyDefault.Display
        : propertyDefault.Display ?? "false";
      return new OptionDefinition(
        Position: position,
        LongForm: propertySymbol.Name,
        ShortForm: null,
        ParameterName: null,
        TypeConstraint: null,
        Description: description,
        ExpectsValue: false,
        IsOptional: true,
        IsRepeated: false,
        ParameterIsOptional: false,
        ResolvedClrTypeName: typeName,
        DefaultValueLiteral: defaultLiteral ?? "false",
        IsInitOnly: initOnly,
        CapabilityDefaultValue: flagDisplay,
        IsRequiredMember: propertySymbol.IsRequired);
    }

    bool repeated = IsRepeatedOptionType(propertySymbol.Type);
    string? typeConstraint = repeated
      ? RepeatedElementConstraint(propertySymbol.Type)
      : GetTypeConstraintFromClrType(typeName);
    return new OptionDefinition(
      Position: position,
      LongForm: propertySymbol.Name,
      ShortForm: null,
      ParameterName: propertySymbol.Name.ToLowerInvariant(),
      TypeConstraint: typeConstraint,
      Description: description,
      ExpectsValue: true,
      IsOptional: !contractRequired,
      IsRepeated: repeated,
      ParameterIsOptional: nullable,
      ResolvedClrTypeName: typeName,
      DefaultValueLiteral: defaultLiteral,
      CapabilityRequired: contractRequired,
      IsInitOnly: initOnly,
      CapabilityDefaultValue: propertyDefault.Display,
      IsRequiredMember: propertySymbol.IsRequired);
  }

  private static OptionDefinition BoolValueOption(
    IPropertySymbol propertySymbol,
    int position,
    string? description,
    PropertyDefault propertyDefault,
    bool isOptional,
    bool parameterIsOptional)
  {
    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    return new OptionDefinition(
      Position: position,
      LongForm: propertySymbol.Name,
      ShortForm: null,
      ParameterName: propertySymbol.Name.ToLowerInvariant(),
      TypeConstraint: "bool",
      Description: description,
      ExpectsValue: true,
      IsOptional: isOptional,
      IsRepeated: false,
      ParameterIsOptional: parameterIsOptional,
      ResolvedClrTypeName: typeName,
      DefaultValueLiteral: propertyDefault.Code,
      CapabilityRequired: !isOptional,
      IsInitOnly: PropertyIsInitOnly(propertySymbol),
      CapabilityDefaultValue: propertyDefault.Display,
      IsRequiredMember: propertySymbol.IsRequired);
  }
}
