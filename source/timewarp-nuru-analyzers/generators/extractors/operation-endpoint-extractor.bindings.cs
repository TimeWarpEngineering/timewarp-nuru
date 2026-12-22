#region Purpose
// Property binding derivation for [Operation] endpoints (EndpointExtractor partial).
#endregion

#region Design
// - Binding name derivation must pick the same name as the segment path, which reports NURU_A005.
// - A referenced-assembly bool documented [DefaultValue(true)] cannot be a flag either; its compiled
//   initializer still runs when the caller omits it.
// - Group options stay on ExtractGroupOptionBindingsFromBaseClasses.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static ImmutableArray<ParameterBinding> BuildPropertyBindings(
    INamedTypeSymbol classNamedTypeSymbol,
    bool hasOperation,
    Compilation? compilation,
    CancellationToken cancellationToken)
  {
    ImmutableArray<ParameterBinding>.Builder propertyBindingsBuilder = ImmutableArray.CreateBuilder<ParameterBinding>();

    foreach (IPropertySymbol propertySymbol in classNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
    {
      if (propertySymbol.SetMethod is null && propertySymbol.IsReadOnly)
        continue;

      foreach (AttributeData attributeData in propertySymbol.GetAttributes())
      {
        if (IsMetadataAttribute(attributeData, ParameterAttributeMetadataName))
        {
          string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          bool isCatchAll = attributeData.NamedArguments.Any(keyValuePair =>
            keyValuePair.Key == "IsCatchAll" && keyValuePair.Value.Value is true);

          string segmentName = ParameterSegmentName(attributeData, propertySymbol, diagnosticsBuilder: null);
          if (isCatchAll)
          {
            propertyBindingsBuilder.Add(ParameterBinding.FromCatchAll(
              parameterName: propertySymbol.Name,
              typeName: typeName,
              segmentName: segmentName));
          }
          else
          {
            propertyBindingsBuilder.Add(ParameterBinding.FromParameter(
              parameterName: propertySymbol.Name,
              typeName: typeName,
              segmentName: segmentName,
              isOptional: propertySymbol.NullableAnnotation == NullableAnnotation.Annotated,
              requiresConversion: typeName != "global::System.String"));
          }

          break;
        }

        if (IsMetadataAttribute(attributeData, OptionAttributeMetadataName))
        {
          string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          string optionLongForm = ExtractOptionLongForm(attributeData, propertySymbol.Name);
          if (typeName is "bool" or "global::System.Boolean")
          {
            PropertyDefault propertyDefault = ExtractPropertyDefaultValueFromSymbol(propertySymbol, compilation, cancellationToken);
            if (IsTrueBoolDefault(propertyDefault))
            {
              propertyBindingsBuilder.Add(ParameterBinding.FromOption(
                parameterName: propertySymbol.Name,
                typeName: typeName,
                optionName: optionLongForm,
                isOptional: true,
                requiresConversion: true));
            }
            else
            {
              propertyBindingsBuilder.Add(ParameterBinding.FromFlag(propertySymbol.Name, optionLongForm));
            }
          }
          else
          {
            propertyBindingsBuilder.Add(ParameterBinding.FromOption(
              parameterName: propertySymbol.Name,
              typeName: typeName,
              optionName: optionLongForm,
              isOptional: true,
              isArray: IsRepeatedOptionType(propertySymbol.Type),
              requiresConversion: typeName != "global::System.String",
              isEnumType: HandlerExtractor.IsEnumBindableType(propertySymbol.Type)));
          }

          break;
        }
      }
    }

    if (hasOperation)
      AddDerivedPropertyBindings(classNamedTypeSymbol, propertyBindingsBuilder, compilation, cancellationToken);

    ExtractGroupOptionBindingsFromBaseClasses(classNamedTypeSymbol, propertyBindingsBuilder, compilation, cancellationToken);
    return propertyBindingsBuilder.ToImmutable();
  }

  private static HandlerDefinition CreateMediatorHandler(
    INamedTypeSymbol classNamedTypeSymbol,
    string messageType,
    bool handlerVisible,
    Compilation compilation,
    CancellationToken cancellationToken,
    EquatableArray<string> constructorArgumentsEquatableArray = default)
  {
    string commandTypeName = classNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    ImmutableArray<ParameterBinding> bindings = BuildPropertyBindings(classNamedTypeSymbol, hasOperation: true, compilation, cancellationToken);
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

  private static void AddDerivedPropertyBindings(
    INamedTypeSymbol classNamedTypeSymbol,
    ImmutableArray<ParameterBinding>.Builder propertyBindingsBuilder,
    Compilation? compilation,
    CancellationToken cancellationToken)
  {
    for (INamedTypeSymbol? namedTypeSymbol = classNamedTypeSymbol;
         namedTypeSymbol is not null && namedTypeSymbol.SpecialType != SpecialType.System_Object;
         namedTypeSymbol = namedTypeSymbol.BaseType)
    {
      if (!SymbolEqualityComparer.Default.Equals(namedTypeSymbol, classNamedTypeSymbol) && HasNuruRouteGroup(namedTypeSymbol))
        continue;

      foreach (IPropertySymbol propertySymbol in namedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (!IsDerivableProperty(propertySymbol) || HasCliMemberAttribute(propertySymbol))
          continue;

        if (propertyBindingsBuilder.Any(eachParameterBinding => eachParameterBinding.ParameterName == propertySymbol.Name))
          continue;

        ParameterBinding? parameterBinding = TryDeriveBinding(propertySymbol, compilation, cancellationToken);
        if (parameterBinding is not null)
          propertyBindingsBuilder.Add(parameterBinding);
      }
    }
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

  private static ParameterBinding? TryDeriveBinding(
    IPropertySymbol propertySymbol,
    Compilation? compilation,
    CancellationToken cancellationToken)
  {
    if (TryDeriveSegment(propertySymbol, 0, compilation, cancellationToken) is not OptionDefinition optionDefinition)
      return null;

    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    if (optionDefinition.IsFlag)
      return ParameterBinding.FromFlag(propertySymbol.Name, optionDefinition.LongForm ?? propertySymbol.Name);

    return ParameterBinding.FromOption(
      parameterName: propertySymbol.Name,
      typeName: typeName,
      optionName: optionDefinition.LongForm ?? propertySymbol.Name,
      isOptional: optionDefinition.IsOptional,
      isArray: optionDefinition.IsRepeated,
      requiresConversion: typeName != "global::System.String",
      isEnumType: HandlerExtractor.IsEnumBindableType(propertySymbol.Type));
  }
}
