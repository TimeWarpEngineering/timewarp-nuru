#region Purpose
// Builds the slot model for JSON binding.
#endregion

#region Design
// - Optional positionals and option values stay nullable until command creation or invocation applies the C# default.
// - Option names match exactly first (`--Quiet` and `--quiet` differ); the same matcher drives command
//   construction so both agree on the slot and its `__supplied_` flag.
// - A required member is always in the object initializer and reads no `__supplied_` flag; constructor
//   arguments are always passed and need none.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static List<Slot> BuildSlots(
    RouteDefinition routeDefinition,
    int routeIndex,
    ImmutableArray<CustomConverterDefinition> converters)
  {
    if (converters.IsDefault)
      converters = [];

    List<Slot> slots = [];
    HashSet<string> ids = [with(StringComparer.Ordinal)];
    foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
    {
      slots.Add(CreateParameterSlot(routeDefinition, parameterDefinition, converters, ids));
    }

    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      slots.Add(CreateOptionSlot(routeDefinition, optionDefinition, converters, ids));
    }

    AssignVariables(routeDefinition, routeIndex, slots);
    return slots;
  }

  private static Slot CreateParameterSlot(
    RouteDefinition routeDefinition,
    ParameterDefinition parameterDefinition,
    ImmutableArray<CustomConverterDefinition> converters,
    HashSet<string> ids)
  {
    string? constraint = StripQuestion(parameterDefinition.TypeConstraint);
    bool nullable = (parameterDefinition.TypeConstraint?.EndsWith('?', StringComparison.Ordinal) ?? false);
    ValueShape valueShape = ShapeFor(constraint, isFlag: false, isList: parameterDefinition.IsCatchAll, isEnum: false, converters: converters);
    if (parameterDefinition.IsCatchAll && valueShape == ValueShape.Text)
      valueShape = ValueShape.TextList;

    CustomConverterDefinition? customConverterDefinition = FindConverter(constraint, converters);
    return new Slot
    {
      Key = parameterDefinition.Name,
      Id = AllocId(parameterDefinition.Name, ids),
      IsOption = false,
      IsFlag = false,
      IsList = parameterDefinition.IsCatchAll,
      IsCatchAll = parameterDefinition.IsCatchAll,
      Required = !parameterDefinition.IsOptional && !parameterDefinition.IsCatchAll,
      RequiredFlag = false,
      IsNullable = nullable,
      BaseConstraint = constraint,
      NumberClr = NumberClr(constraint),
      NumberKeyword = NumberClr(constraint),
      CustomConverterDefinition = customConverterDefinition,
      ValueShape = valueShape,
      ExpectedType = Expected(constraint, valueShape, null),
      ParameterDefinition = parameterDefinition,
      Unresolved = UnknownTypeConstraintValidator.IsUnresolved(routeDefinition, parameterDefinition, converters)
    };
  }

  private static Slot CreateOptionSlot(
    RouteDefinition routeDefinition,
    OptionDefinition optionDefinition,
    ImmutableArray<CustomConverterDefinition> converters,
    HashSet<string> ids)
  {
    string key = optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "option";
    if (optionDefinition.IsJsonValue)
    {
      return new Slot
      {
        Key = key,
        Id = AllocId(key, ids),
        IsOption = true,
        IsFlag = false,
        IsList = false,
        IsCatchAll = false,
        Required = optionDefinition.CapabilityRequired == true,
        RequiredFlag = false,
        IsNullable = optionDefinition.ParameterIsOptional,
        DeclaredType = optionDefinition.ResolvedClrTypeName,
        OptionDefinition = optionDefinition,
        ValueShape = ValueShape.Json,
        ExpectedType = optionDefinition.IsJsonStringValue ? "string" : "json"
      };
    }

    string? constraint = StripQuestion(optionDefinition.TypeConstraint);
    bool nullable = (optionDefinition.TypeConstraint?.EndsWith('?', StringComparison.Ordinal) ?? false) || optionDefinition.ParameterIsOptional;
    bool requiredFlag = optionDefinition.IsFlag && !optionDefinition.IsOptional && !optionDefinition.IsFlagBound(routeDefinition);
    bool isList = optionDefinition.IsRepeated;
    ValueShape valueShape;
    if (optionDefinition.IsFlag)
    {
      valueShape = ValueShape.Bool;
    }
    else
    {
      valueShape = ShapeFor(constraint, isFlag: false, isList: isList, isEnum: false, converters: converters);
      if (isList && valueShape == ValueShape.Text)
        valueShape = ValueShape.TextList;
      if (isList && valueShape == ValueShape.Number)
        valueShape = ValueShape.NumberList;
    }

    return new Slot
    {
      Key = key,
      Id = AllocId(key, ids),
      IsOption = true,
      IsFlag = optionDefinition.IsFlag,
      IsList = isList,
      IsCatchAll = false,
      Required = !optionDefinition.IsFlag && !optionDefinition.IsOptional && !optionDefinition.ParameterIsOptional,
      RequiredFlag = requiredFlag,
      IsNullable = nullable && !optionDefinition.IsFlag,
      BaseConstraint = optionDefinition.IsFlag ? "bool" : constraint,
      NumberClr = NumberClr(constraint),
      NumberKeyword = NumberClr(constraint),
      CustomConverterDefinition = FindConverter(constraint, converters),
      OptionDefinition = optionDefinition,
      ValueShape = valueShape,
      ExpectedType = optionDefinition.IsFlag ? "bool" : Expected(constraint, valueShape, null),
      Unresolved = UnknownTypeConstraintValidator.IsUnresolved(routeDefinition, optionDefinition, converters)
    };
  }

  private static void AssignVariables(RouteDefinition routeDefinition, int routeIndex, List<Slot> slots)
  {
    if (routeDefinition.HandlerDefinition.ParametersEquatableArray.IsDefaultOrEmpty)
      return;

    List<ParameterDefinition> routeParams = [.. routeDefinition.Parameters];
    int routeParamIndex = 0;
    foreach (ParameterBinding parameterBinding in routeDefinition.HandlerDefinition.ParametersEquatableArray)
    {
      if (parameterBinding.BindingSource is BindingSource.Service or BindingSource.CancellationToken)
        continue;

      Slot? slot = null;
      ParameterDefinition? routeParameterDefinition = null;
      OptionDefinition? optionDefinition = null;
      if (parameterBinding.BindingSource is BindingSource.Parameter or BindingSource.CatchAll)
      {
        if (routeParamIndex < routeParams.Count)
        {
          routeParameterDefinition = routeParams[routeParamIndex];
          slot = slots.FirstOrDefault(eachSlot => !eachSlot.IsOption && ReferenceEquals(eachSlot.ParameterDefinition, routeParameterDefinition));
          routeParamIndex++;
        }
      }
      else if (parameterBinding.BindingSource is BindingSource.Option or BindingSource.Flag)
      {
        OptionDefinition? matchedOptionDefinition = OptionBindingMatcher.Match(routeDefinition, parameterBinding);
        slot = matchedOptionDefinition is not null
          ? slots.FirstOrDefault(eachSlot => eachSlot.IsOption && ReferenceEquals(eachSlot.OptionDefinition, matchedOptionDefinition))
          : null;
        slot ??= slots.FirstOrDefault(eachSlot => eachSlot.IsOption && OptionSlotMatches(eachSlot, parameterBinding, StringComparison.Ordinal))
          ?? slots.FirstOrDefault(eachSlot =>
            eachSlot.IsOption && eachSlot.VariableName is null && OptionSlotMatches(eachSlot, parameterBinding, StringComparison.OrdinalIgnoreCase));
        optionDefinition = slot?.OptionDefinition;
      }

      if (slot is null)
        continue;

      string variable = CaptureName(routeDefinition, routeIndex, parameterBinding, routeParameterDefinition, optionDefinition);
      bool isEnum = parameterBinding.IsEnumType;
      string? enumType = isEnum ? StripQuestion(parameterBinding.ParameterTypeName) : slot.EnumTypeName;
      if (isEnum && slot.IsList)
      {
        enumType = StripQuestion(UnwrapElement(parameterBinding.ParameterTypeName ?? string.Empty));
      }

      ValueShape valueShape = slot.ValueShape;
      if (isEnum)
      {
        valueShape = slot.IsList ? ValueShape.EnumList : ValueShape.Enum;
      }

      bool nullable = slot.IsNullable || (parameterBinding.ParameterTypeName?.EndsWith('?', StringComparison.Ordinal) ?? false);
      string? declared = parameterBinding.ParameterTypeName ?? slot.DeclaredType ?? "string";
      if ((routeParameterDefinition is { IsOptional: true, IsCatchAll: false } || optionDefinition is { ParameterIsOptional: true })
          && parameterBinding.HasDefaultValue
          && !declared.EndsWith('?', StringComparison.Ordinal))
      {
        declared += "?";
      }

      string? constraint = slot.BaseConstraint;
      if (isEnum)
        constraint ??= enumType;

      slots[slots.IndexOf(slot)] = new Slot
      {
        Key = slot.Key,
        Id = slot.Id,
        IsOption = slot.IsOption,
        IsFlag = slot.IsFlag || parameterBinding.BindingSource == BindingSource.Flag,
        IsList = slot.IsList || parameterBinding.IsArray,
        IsCatchAll = slot.IsCatchAll || parameterBinding.BindingSource == BindingSource.CatchAll,
        Required = slot.Required,
        RequiredFlag = slot.RequiredFlag,
        IsNullable = nullable,
        BaseConstraint = constraint,
        DeclaredType = declared,
        VariableName = variable,
        EnumTypeName = enumType,
        NumberClr = slot.NumberClr ?? NumberClr(StripQuestion(declared)),
        NumberKeyword = slot.NumberKeyword ?? NumberClr(StripQuestion(declared)),
        CustomConverterDefinition = slot.CustomConverterDefinition ?? FindConverter(StripQuestion(declared), []),
        OptionDefinition = slot.OptionDefinition,
        ValueShape = valueShape,
        ExpectedType = isEnum ? (enumType ?? "enum") : slot.ExpectedType,
        ParameterDefinition = slot.ParameterDefinition,
        Unresolved = slot.Unresolved
      };
    }
  }

  private static bool OptionSlotMatches(Slot slot, ParameterBinding parameterBinding, StringComparison stringComparison)
  {
    return string.Equals(slot.Key, parameterBinding.SourceName, stringComparison)
      || string.Equals(slot.OptionDefinition?.ShortForm, parameterBinding.SourceName, stringComparison)
      || string.Equals(slot.OptionDefinition?.ParameterName, parameterBinding.ParameterName, stringComparison);
  }

  private static bool NeedsJsonSuppliedFlag(RouteDefinition routeDefinition, OptionDefinition optionDefinition)
  {
    if (optionDefinition.DefaultValueLiteral != EndpointExtractor.UnemittableDefaultLiteral || optionDefinition.IsRequiredMember)
      return false;

    ParameterBinding? matchParameterBinding = routeDefinition.HandlerDefinition.RouteParameters.FirstOrDefault(parameterBinding =>
      ReferenceEquals(OptionBindingMatcher.Match(routeDefinition, parameterBinding), optionDefinition));
    if (matchParameterBinding is null)
      return false;

    if (!routeDefinition.HandlerDefinition.ConstructorArgumentsEquatableArray.IsDefaultOrEmpty)
    {
      foreach (string propertyName in routeDefinition.HandlerDefinition.ConstructorArgumentsEquatableArray)
      {
        if (string.Equals(matchParameterBinding.ParameterName, propertyName, StringComparison.Ordinal))
          return false;
      }
    }

    return true;
  }

  private static string CaptureName(
    RouteDefinition routeDefinition,
    int routeIndex,
    ParameterBinding parameterBinding,
    ParameterDefinition? routeParameterDefinition,
    OptionDefinition? optionDefinition)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Method)
      return CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName);

    if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command)
    {
      return parameterBinding.BindingSource switch
      {
        BindingSource.CatchAll => $"__{CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)}_{routeIndex}",
        BindingSource.Parameter => CSharpIdentifierUtils.EscapeIfKeyword(CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)),
        BindingSource.Flag => CSharpIdentifierUtils.EscapeIfKeyword(CSharpIdentifierUtils.ToCamelCase(parameterBinding.SourceName)),
        BindingSource.Option => CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName.ToLowerInvariant()),
        _ => CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName.ToLowerInvariant())
      };
    }

    if (parameterBinding.BindingSource is BindingSource.Parameter or BindingSource.CatchAll)
    {
      if (routeParameterDefinition is null)
        return CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName);

      bool isStringTypedCatchAll = routeParameterDefinition.IsCatchAll
        && TypeConversionMap.IsStringConstraint(routeParameterDefinition.TypeConstraint);
      if (routeParameterDefinition.IsCatchAll && (!routeParameterDefinition.HasTypeConstraint || isStringTypedCatchAll))
        return $"__{routeParameterDefinition.CamelCaseName}_{routeIndex}";

      return CSharpIdentifierUtils.EscapeIfKeyword(routeParameterDefinition.CamelCaseName);
    }

    if (optionDefinition is not null)
    {
      string optVarName = optionDefinition.ExpectsValue
        ? CSharpIdentifierUtils.ToCamelCase(optionDefinition.ParameterName ?? optionDefinition.LongForm ?? optionDefinition.ShortForm ?? parameterBinding.ParameterName)
        : CSharpIdentifierUtils.ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? parameterBinding.ParameterName);
      return CSharpIdentifierUtils.EscapeIfKeyword(optVarName);
    }

    return CSharpIdentifierUtils.EscapeIfKeyword(parameterBinding.ParameterName);
  }

  private static ValueShape ShapeFor(
    string? constraint,
    bool isFlag,
    bool isList,
    bool isEnum,
    ImmutableArray<CustomConverterDefinition> converters)
  {
    _ = converters;
    if (isFlag || IsBoolName(constraint))
      return isList ? ValueShape.TextList : ValueShape.Bool;

    if (isEnum)
      return isList ? ValueShape.EnumList : ValueShape.Enum;

    if (NumberClr(constraint) is not null)
      return isList ? ValueShape.NumberList : ValueShape.Number;

    return isList ? ValueShape.TextList : ValueShape.Text;
  }
}
