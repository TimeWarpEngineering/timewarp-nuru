#region Purpose
// EndpointExtractor partial: group hierarchy, group aliases and [GroupOption] extraction from base classes.
#endregion

#region Design
// - GroupInfo.GroupPrefixes holds per-group prefixes in root-to-leaf order, one entry per [NuruRouteGroup]
//   class with a non-empty prefix. GroupAliasDefinition.GroupPrefixIndex indexes into it.
// - The inheritance chain is walked leaf to root and then reversed, so alias indices collected leaf-to-root
//   are recomputed as (groupIndex - 1 - i).
// - ExtractGroupInfo always returns the full hierarchy; filtering by group type happens later in
//   FilterEndpointsForApp.
// - Group option names must be derived the same way in ExtractGroupOptionFromAttribute and the long-form-name
//   helper, so bindings and segments agree.
// - Group options are optional by default; properties without setters are skipped when building bindings.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private readonly record struct GroupAliasDefinition(
    string Alias,
    int GroupPrefixIndex);

  private readonly record struct GroupInfo
  (
    ImmutableArray<string> TypeHierarchy,
    string? FullPrefix,
    ImmutableArray<GroupAliasDefinition> GroupAliases,
    ImmutableArray<string> GroupPrefixes,
    ImmutableArray<GroupDescriptionDefinition> GroupDescriptions
  );

  private static GroupInfo ExtractGroupInfo(INamedTypeSymbol classNamedTypeSymbol)
  {
    if (classNamedTypeSymbol.BaseType is null)
    {
      return new GroupInfo
      (
        TypeHierarchy: [],
        FullPrefix: null,
        GroupAliases: [],
        GroupPrefixes: [],
        GroupDescriptions: []
      );
    }

    List<string> typeHierarchyReversed = [];
    List<string> prefixesReversed = [];
    List<GroupAliasDefinition> groupAliasesReversed = [];
    List<string?> descriptionsReversed = [];

    INamedTypeSymbol? currentNamedTypeSymbol = classNamedTypeSymbol.BaseType;
    int groupIndex = 0;

    while (currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object)
    {
      string typeFullName = currentNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      typeHierarchyReversed.Add(typeFullName);

      string? prefix = null;
      string? groupDescription = null;
      foreach (AttributeData attributeData in currentNamedTypeSymbol.GetAttributes())
      {
        if (!IsMetadataAttribute(attributeData, NuruRouteGroupAttributeMetadataName))
          continue;

        if (attributeData.ConstructorArguments.Length > 0 &&
            attributeData.ConstructorArguments[0].Value is string p &&
            !string.IsNullOrEmpty(p))
        {
          prefix = p;
          groupDescription = NamedString(attributeData, "Description");
          break;
        }
      }

      prefixesReversed.Add(prefix ?? "");
      descriptionsReversed.Add(string.IsNullOrWhiteSpace(groupDescription) ? null : groupDescription);

      if (!string.IsNullOrEmpty(prefix))
      {
        foreach (AttributeData attributeData in currentNamedTypeSymbol.GetAttributes())
        {
          string? attributeName = attributeData.AttributeClass?.Name;
          if (attributeName != NuruRouteAliasAttributeName && attributeName != $"{NuruRouteAliasAttributeName}Attribute")
            continue;

          if (attributeData.ConstructorArguments.Length > 0)
          {
            TypedConstant argumentsArrayTypedConstant = attributeData.ConstructorArguments[0];

            if (argumentsArrayTypedConstant.Values.Length > 0)
            {
              foreach (TypedConstant valueTypedConstant in argumentsArrayTypedConstant.Values)
              {
                if (valueTypedConstant.Value is string alias)
                  groupAliasesReversed.Add(new GroupAliasDefinition(alias, groupIndex));
              }
            }
            else if (argumentsArrayTypedConstant.Value is string singleAlias)
            {
              groupAliasesReversed.Add(new GroupAliasDefinition(singleAlias, groupIndex));
            }
          }
        }

        groupIndex++;
      }

      currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType;
    }

    typeHierarchyReversed.Reverse();
    prefixesReversed.Reverse();
    descriptionsReversed.Reverse();

    List<GroupAliasDefinition> recalculatedAliases = [];
    foreach (GroupAliasDefinition groupAliasDefinition in groupAliasesReversed)
    {
      int newIndex = groupIndex - 1 - groupAliasDefinition.GroupPrefixIndex;
      recalculatedAliases.Add(new GroupAliasDefinition(groupAliasDefinition.Alias, newIndex));
    }

    recalculatedAliases.Reverse();

    ImmutableArray<string> typeHierarchy = [.. typeHierarchyReversed];

    string? fullPrefix = prefixesReversed.Any(p => !string.IsNullOrEmpty(p))
      ? string.Join(" ", prefixesReversed.Where(p => !string.IsNullOrEmpty(p)))
      : null;

    return new GroupInfo
    (
      TypeHierarchy: typeHierarchy,
      FullPrefix: fullPrefix,
      GroupAliases: [.. recalculatedAliases],
      GroupPrefixes: [.. prefixesReversed.Where(p => !string.IsNullOrEmpty(p))],
      GroupDescriptions: BuildGroupDescriptions(prefixesReversed, descriptionsReversed)
    );
  }

  private static ImmutableArray<GroupDescriptionDefinition> BuildGroupDescriptions
  (
    List<string> prefixes,
    List<string?> descriptions
  )
  {
    ImmutableArray<GroupDescriptionDefinition>.Builder resultBuilder = ImmutableArray.CreateBuilder<GroupDescriptionDefinition>();
    List<string> path = [];
    for (int i = 0; i < prefixes.Count; i++)
    {
      if (string.IsNullOrEmpty(prefixes[i]))
        continue;

      path.Add(prefixes[i]);
      if (descriptions[i] is string description)
        resultBuilder.Add(new GroupDescriptionDefinition(string.Join(" ", path), description));
    }

    return resultBuilder.ToImmutable();
  }

  private static ImmutableArray<SegmentDefinition> ExtractGroupOptionsFromBaseClasses
  (
    INamedTypeSymbol classNamedTypeSymbol,
    Compilation compilation,
    int startPosition,
    CancellationToken cancellationToken
  )
  {
    if (classNamedTypeSymbol.BaseType is null)
      return [];

    ImmutableArray<SegmentDefinition>.Builder optionsBuilder = ImmutableArray.CreateBuilder<SegmentDefinition>();
    int position = startPosition;
    INamedTypeSymbol? currentNamedTypeSymbol = classNamedTypeSymbol.BaseType;

    while (currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        foreach (AttributeData attributeData in propertySymbol.GetAttributes())
        {
          string? attributeName = attributeData.AttributeClass?.Name;
          if (attributeName != GroupOptionAttributeName && attributeName != $"{GroupOptionAttributeName}Attribute")
            continue;

          OptionDefinition? optionDefinition = ExtractGroupOptionFromAttribute(propertySymbol, attributeData, position++, compilation, cancellationToken);
          if (optionDefinition is not null)
            optionsBuilder.Add(optionDefinition);
        }
      }

      currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType;
    }

    return optionsBuilder.ToImmutable();
  }

  private static OptionDefinition? ExtractGroupOptionFromAttribute
  (
    IPropertySymbol propertySymbol,
    AttributeData attributeData,
    int position,
    Compilation? compilation,
    CancellationToken cancellationToken
  )
  {
    string longForm = propertySymbol.Name.ToLowerInvariant();
    string? shortForm = null;
    string? description = null;
    bool isOptional = true;
    bool isRepeated = false;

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
      }
    }

    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    isRepeated = IsRepeatedOptionType(propertySymbol.Type);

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

  private static void ExtractGroupOptionBindingsFromBaseClasses
  (
    INamedTypeSymbol classNamedTypeSymbol,
    ImmutableArray<ParameterBinding>.Builder propertyBindingsBuilder,
    Compilation? compilation,
    CancellationToken cancellationToken
  )
  {
    if (classNamedTypeSymbol.BaseType is null)
      return;

    INamedTypeSymbol? currentNamedTypeSymbol = classNamedTypeSymbol.BaseType;

    while (currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (propertySymbol.SetMethod is null && propertySymbol.IsReadOnly)
          continue;

        foreach (AttributeData attributeData in propertySymbol.GetAttributes())
        {
          string? attributeName = attributeData.AttributeClass?.Name;
          if (attributeName != GroupOptionAttributeName && attributeName != $"{GroupOptionAttributeName}Attribute")
            continue;

          string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          string optionLongForm = ExtractGroupOptionLongForm(attributeData, propertySymbol.Name);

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

      currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType;
    }
  }

  private static string ExtractGroupOptionLongForm(AttributeData attributeData, string propertyName)
  {
    string longForm = propertyName.ToLowerInvariant();

    if (attributeData.ConstructorArguments.Length > 0 && attributeData.ConstructorArguments[0].Value is string ctorLongForm)
      longForm = ctorLongForm.TrimStart('-');

    foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
    {
      if (namedArgumentKeyValuePair.Key == "LongName")
      {
        longForm = (namedArgumentKeyValuePair.Value.Value as string)?.TrimStart('-') ?? longForm;
        break;
      }
    }

    return longForm;
  }
}
