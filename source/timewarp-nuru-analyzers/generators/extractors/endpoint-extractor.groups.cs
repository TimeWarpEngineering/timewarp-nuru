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

  private static GroupInfo ExtractGroupInfo(INamedTypeSymbol classSymbol)
  {
    if (classSymbol.BaseType is null)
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

    INamedTypeSymbol? current = classSymbol.BaseType;
    int groupIndex = 0;

    while (current is not null && current.SpecialType != SpecialType.System_Object)
    {
      string typeFullName = current.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
      typeHierarchyReversed.Add(typeFullName);

      string? prefix = null;
      string? groupDescription = null;
      foreach (AttributeData attribute in current.GetAttributes())
      {
        if (!IsMetadataAttribute(attribute, NuruRouteGroupAttributeMetadataName))
          continue;

        if (attribute.ConstructorArguments.Length > 0 &&
            attribute.ConstructorArguments[0].Value is string p &&
            !string.IsNullOrEmpty(p))
        {
          prefix = p;
          groupDescription = NamedString(attribute, "Description");
          break;
        }
      }

      prefixesReversed.Add(prefix ?? "");
      descriptionsReversed.Add(string.IsNullOrWhiteSpace(groupDescription) ? null : groupDescription);

      if (!string.IsNullOrEmpty(prefix))
      {
        foreach (AttributeData attribute in current.GetAttributes())
        {
          string? attributeName = attribute.AttributeClass?.Name;
          if (attributeName != NuruRouteAliasAttributeName && attributeName != $"{NuruRouteAliasAttributeName}Attribute")
            continue;

          if (attribute.ConstructorArguments.Length > 0)
          {
            TypedConstant argsArray = attribute.ConstructorArguments[0];

            if (argsArray.Values.Length > 0)
            {
              foreach (TypedConstant value in argsArray.Values)
              {
                if (value.Value is string alias)
                  groupAliasesReversed.Add(new GroupAliasDefinition(alias, groupIndex));
              }
            }
            else if (argsArray.Value is string singleAlias)
            {
              groupAliasesReversed.Add(new GroupAliasDefinition(singleAlias, groupIndex));
            }
          }
        }

        groupIndex++;
      }

      current = current.BaseType;
    }

    typeHierarchyReversed.Reverse();
    prefixesReversed.Reverse();
    descriptionsReversed.Reverse();

    List<GroupAliasDefinition> recalculatedAliases = [];
    foreach (GroupAliasDefinition alias in groupAliasesReversed)
    {
      int newIndex = groupIndex - 1 - alias.GroupPrefixIndex;
      recalculatedAliases.Add(new GroupAliasDefinition(alias.Alias, newIndex));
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
    ImmutableArray<GroupDescriptionDefinition>.Builder result = ImmutableArray.CreateBuilder<GroupDescriptionDefinition>();
    List<string> path = [];
    for (int i = 0; i < prefixes.Count; i++)
    {
      if (string.IsNullOrEmpty(prefixes[i]))
        continue;

      path.Add(prefixes[i]);
      if (descriptions[i] is string description)
        result.Add(new GroupDescriptionDefinition(string.Join(" ", path), description));
    }

    return result.ToImmutable();
  }

  private static ImmutableArray<SegmentDefinition> ExtractGroupOptionsFromBaseClasses
  (
    INamedTypeSymbol classSymbol,
    Compilation compilation,
    int startPosition,
    CancellationToken cancellationToken
  )
  {
    if (classSymbol.BaseType is null)
      return [];

    ImmutableArray<SegmentDefinition>.Builder options = ImmutableArray.CreateBuilder<SegmentDefinition>();
    int position = startPosition;
    INamedTypeSymbol? current = classSymbol.BaseType;

    while (current is not null && current.SpecialType != SpecialType.System_Object)
    {
      foreach (IPropertySymbol property in current.GetMembers().OfType<IPropertySymbol>())
      {
        foreach (AttributeData attribute in property.GetAttributes())
        {
          string? attributeName = attribute.AttributeClass?.Name;
          if (attributeName != GroupOptionAttributeName && attributeName != $"{GroupOptionAttributeName}Attribute")
            continue;

          OptionDefinition? option = ExtractGroupOptionFromAttribute(property, attribute, position++, compilation, cancellationToken);
          if (option is not null)
            options.Add(option);
        }
      }

      current = current.BaseType;
    }

    return options.ToImmutable();
  }

  private static OptionDefinition? ExtractGroupOptionFromAttribute
  (
    IPropertySymbol property,
    AttributeData attribute,
    int position,
    Compilation? compilation,
    CancellationToken cancellationToken
  )
  {
    string longForm = property.Name.ToLowerInvariant();
    string? shortForm = null;
    string? description = null;
    bool isOptional = true;
    bool isRepeated = false;

    if (attribute.ConstructorArguments.Length > 0 && attribute.ConstructorArguments[0].Value is string ctorLongForm)
      longForm = ctorLongForm.TrimStart('-');

    if (attribute.ConstructorArguments.Length > 1 && attribute.ConstructorArguments[1].Value is string ctorShortForm)
      shortForm = ctorShortForm.TrimStart('-');

    foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
    {
      switch (namedArg.Key)
      {
        case "LongName":
          longForm = (namedArg.Value.Value as string)?.TrimStart('-') ?? longForm;
          break;
        case "ShortName":
          shortForm = (namedArg.Value.Value as string)?.TrimStart('-');
          break;
        case "Description":
          description = namedArg.Value.Value as string;
          break;
        case "IsRequired":
          isOptional = namedArg.Value.Value is not true;
          break;
      }
    }

    string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    isRepeated = IsRepeatedOptionType(property.Type);

    PropertyDefault propertyDefault = ExtractPropertyDefaultValueFromSymbol(property, compilation, cancellationToken);
    bool isBool = typeName is "bool" or "global::System.Boolean";
    bool isFlag = isBool && !IsTrueBoolDefault(propertyDefault);

    return new OptionDefinition(
      Position: position,
      LongForm: longForm,
      ShortForm: shortForm,
      ParameterName: isFlag ? null : property.Name.ToLowerInvariant(),
      TypeConstraint: isFlag ? null : GetTypeConstraintFromClrType(typeName),
      Description: description,
      ExpectsValue: !isFlag,
      IsOptional: isOptional,
      IsRepeated: isRepeated,
      ParameterIsOptional: property.NullableAnnotation == NullableAnnotation.Annotated,
      ResolvedClrTypeName: typeName,
      DefaultValueLiteral: propertyDefault.Code,
      IsInitOnly: PropertyIsInitOnly(property),
      CapabilityDefaultValue: propertyDefault.Display,
      IsRequiredMember: property.IsRequired);
  }

  private static void ExtractGroupOptionBindingsFromBaseClasses
  (
    INamedTypeSymbol classSymbol,
    ImmutableArray<ParameterBinding>.Builder propertyBindings,
    Compilation? compilation,
    CancellationToken cancellationToken
  )
  {
    if (classSymbol.BaseType is null)
      return;

    INamedTypeSymbol? current = classSymbol.BaseType;

    while (current is not null && current.SpecialType != SpecialType.System_Object)
    {
      foreach (IPropertySymbol property in current.GetMembers().OfType<IPropertySymbol>())
      {
        if (property.SetMethod is null && property.IsReadOnly)
          continue;

        foreach (AttributeData attribute in property.GetAttributes())
        {
          string? attributeName = attribute.AttributeClass?.Name;
          if (attributeName != GroupOptionAttributeName && attributeName != $"{GroupOptionAttributeName}Attribute")
            continue;

          string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
          string optionLongForm = ExtractGroupOptionLongForm(attribute, property.Name);

          if (typeName is "bool" or "global::System.Boolean")
          {
            PropertyDefault propertyDefault = ExtractPropertyDefaultValueFromSymbol(property, compilation, cancellationToken);
            if (IsTrueBoolDefault(propertyDefault))
            {
              propertyBindings.Add(ParameterBinding.FromOption(
                parameterName: property.Name,
                typeName: typeName,
                optionName: optionLongForm,
                isOptional: true,
                requiresConversion: true));
            }
            else
            {
              propertyBindings.Add(ParameterBinding.FromFlag(property.Name, optionLongForm));
            }
          }
          else
          {
            propertyBindings.Add(ParameterBinding.FromOption(
              parameterName: property.Name,
              typeName: typeName,
              optionName: optionLongForm,
              isOptional: true,
              isArray: IsRepeatedOptionType(property.Type),
              requiresConversion: typeName != "global::System.String",
              isEnumType: HandlerExtractor.IsEnumBindableType(property.Type)));
          }

          break;
        }
      }

      current = current.BaseType;
    }
  }

  private static string ExtractGroupOptionLongForm(AttributeData attribute, string propertyName)
  {
    string longForm = propertyName.ToLowerInvariant();

    if (attribute.ConstructorArguments.Length > 0 && attribute.ConstructorArguments[0].Value is string ctorLongForm)
      longForm = ctorLongForm.TrimStart('-');

    foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
    {
      if (namedArg.Key == "LongName")
      {
        longForm = (namedArg.Value.Value as string)?.TrimStart('-') ?? longForm;
        break;
      }
    }

    return longForm;
  }
}
