#region Purpose
// EndpointExtractor partial: message type inference and [Parameter] property segment extraction.
#endregion

#region Design
// [Parameter] Order is the positional order. Two or more parameters that omit it report NURU_A002.
// Name, when set, is the route segment name (lowercased) and must be an identifier.
// A name that is not an identifier reports NURU_A005 and the property name is used instead.
// A catch-all stays last. IsRaw is {**name}. It must be IsCatchAll, and the route's only
// parameter, with no options and no type constraint (NURU_S011). IsRaw alone does not
// become a catch-all: a scalar would otherwise be assigned string[].
// [Option] reading lives in endpoint-extractor.option-attributes.cs.
// - Message type precedence is Query, then IdempotentCommand, then Command, independent of interface order,
//   because IIdempotentCommand<T> derives ICommand<T> and a first-match scan could classify it as a plain
//   Command.
// - Inherited public settable members are options too: bindings already include them, so the route must
//   declare the same locals.
// - A derived member that redeclares a base property under a different option name is skipped by declared
//   name, not option spelling.
// - Group options stay on ExtractGroupOptionsFromBaseClasses.
// - A raw catch-all may share the endpoint with leading literals only; literals come from [NuruRoute] and are
//   not in the segment list.
// - The [Parameter] name must follow the route parser's identifier rule so the matcher local and command-
//   construction local both compile.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static string InferMessageType(INamedTypeSymbol classNamedTypeSymbol)
  {
    bool isCommand = false;
    bool isIdempotent = false;

    foreach (INamedTypeSymbol interfaceNamedTypeSymbol in classNamedTypeSymbol.AllInterfaces)
    {
      if (!IsMediatorInterface(interfaceNamedTypeSymbol))
        continue;

      switch (interfaceNamedTypeSymbol.Name)
      {
        case "IQuery":
          return "Query";
        case "IIdempotentCommand":
          isCommand = true;
          isIdempotent = true;
          break;
        case "ICommand":
          isCommand = true;
          break;
        case "IIdempotent":
          isIdempotent = true;
          break;
      }
    }

    if (!isCommand)
      return "Unspecified";

    return isIdempotent ? "IdempotentCommand" : "Command";
  }

  private static bool IsMediatorInterface(INamedTypeSymbol interfaceNamedTypeSymbol) =>
    interfaceNamedTypeSymbol.ContainingNamespace?.ToDisplayString() == MediatorNamespace;

  private static ImmutableArray<SegmentDefinition> ExtractSegmentsFromProperties
  (
    INamedTypeSymbol classNamedTypeSymbol,
    Compilation compilation,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder,
    bool deriveUnmarkedMembers,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<SegmentDefinition>.Builder segmentsBuilder = ImmutableArray.CreateBuilder<SegmentDefinition>();
    List<PendingParameter> pendingParameters = [];
    int position = 100;
    int declarationIndex = 0;

    HashSet<string> seenPropertyNames = [with(StringComparer.Ordinal)];

    foreach (IPropertySymbol propertySymbol in classNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
    {
      seenPropertyNames.Add(propertySymbol.Name);
      SegmentDefinition? segmentDefinition = ExtractSegmentFromPropertySymbol(
        propertySymbol,
        position++,
        compilation,
        diagnosticsBuilder,
        out int parameterOrder,
        out bool isParameter,
        cancellationToken);
      if (segmentDefinition is null && deriveUnmarkedMembers)
        segmentDefinition = TryDeriveSegment(propertySymbol, position - 1, compilation, cancellationToken);
      if (segmentDefinition is null)
        continue;

      if (isParameter)
      {
        pendingParameters.Add(new PendingParameter(
          segmentsBuilder.Count,
          parameterOrder,
          declarationIndex,
          segmentDefinition is ParameterDefinition { IsCatchAll: true },
          propertySymbol.Name,
          propertySymbol.Locations.FirstOrDefault() ?? Location.None));
        declarationIndex++;
      }

      segmentsBuilder.Add(segmentDefinition);
    }

    if (deriveUnmarkedMembers)
    {
      for (INamedTypeSymbol? baseNamedTypeSymbol = classNamedTypeSymbol.BaseType;
           baseNamedTypeSymbol is not null && baseNamedTypeSymbol.SpecialType != SpecialType.System_Object;
           baseNamedTypeSymbol = baseNamedTypeSymbol.BaseType)
      {
        if (HasNuruRouteGroup(baseNamedTypeSymbol))
          continue;

        foreach (IPropertySymbol propertySymbol in baseNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
        {
          if (!seenPropertyNames.Add(propertySymbol.Name))
            continue;

          SegmentDefinition? inheritedSegmentDefinition = TryDeriveSegment(
            propertySymbol,
            position,
            compilation,
            cancellationToken);
          if (inheritedSegmentDefinition is null)
            continue;

          segmentsBuilder.Add(inheritedSegmentDefinition);
          position++;
        }
      }
    }

    ImmutableArray<SegmentDefinition> groupOptions = ExtractGroupOptionsFromBaseClasses(
      classNamedTypeSymbol,
      compilation,
      position,
      cancellationToken);
    segmentsBuilder.AddRange(groupOptions);

    ReportMissingParameterOrder(pendingParameters, diagnosticsBuilder);
    ReorderParametersByOrder(segmentsBuilder, pendingParameters);
    ReportRawCatchAllNotAlone(classNamedTypeSymbol, segmentsBuilder, diagnosticsBuilder);
    return segmentsBuilder.ToImmutable();
  }

  private static void ReportRawCatchAllNotAlone(
    INamedTypeSymbol classNamedTypeSymbol,
    ImmutableArray<SegmentDefinition>.Builder segmentsBuilder,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder)
  {
    List<ParameterDefinition> parameters = [];
    bool hasOption = false;
    bool hasEndOfOptions = false;
    foreach (SegmentDefinition segmentDefinition in segmentsBuilder)
    {
      switch (segmentDefinition)
      {
        case ParameterDefinition parameterDefinition:
          parameters.Add(parameterDefinition);
          break;
        case OptionDefinition:
          hasOption = true;
          break;
        case EndOfOptionsSeparatorDefinition:
          hasEndOfOptions = true;
          break;
      }
    }

    foreach (ParameterDefinition rawParameterDefinition in parameters)
    {
      if (!rawParameterDefinition.IsRaw)
        continue;

      if (parameters.Count == 1 && !hasOption && !hasEndOfOptions && !rawParameterDefinition.HasTypeConstraint && rawParameterDefinition.IsCatchAll)
        continue;

      diagnosticsBuilder.Add(Diagnostic.Create(
        DiagnosticDescriptors.RawCatchAllNotAloneDiagnosticDescriptor,
        LocationForRawParameter(classNamedTypeSymbol, rawParameterDefinition.Name),
        rawParameterDefinition.Name));
    }
  }

  private static Location LocationForRawParameter(INamedTypeSymbol classNamedTypeSymbol, string parameterName)
  {
    foreach (IPropertySymbol propertySymbol in classNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
    {
      if (string.Equals(propertySymbol.Name, parameterName, StringComparison.OrdinalIgnoreCase))
        return propertySymbol.Locations.FirstOrDefault() ?? Location.None;
    }

    return classNamedTypeSymbol.Locations.FirstOrDefault() ?? Location.None;
  }

  private readonly record struct PendingParameter(
    int SegmentIndex,
    int Order,
    int DeclarationIndex,
    bool IsCatchAll,
    string PropertyName,
    Location Location);

  private static void ReportMissingParameterOrder(
    List<PendingParameter> parameters,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder)
  {
    if (parameters.Count < 2)
      return;

    foreach (PendingParameter pendingParameter in parameters)
    {
      if (pendingParameter.Order >= 0)
        continue;

      diagnosticsBuilder.Add(Diagnostic.Create(
        DiagnosticDescriptors.MultipleParametersRequireOrderDiagnosticDescriptor,
        pendingParameter.Location,
        pendingParameter.PropertyName));
    }
  }

  private static void ReorderParametersByOrder(
    ImmutableArray<SegmentDefinition>.Builder segmentsBuilder,
    List<PendingParameter> parameters)
  {
    if (parameters.Count < 2)
      return;

    List<PendingParameter> sorted = [.. parameters];
    sorted.Sort(static (pendingParameter, eachPendingParameter) =>
    {
      int catchAll = pendingParameter.IsCatchAll.CompareTo(eachPendingParameter.IsCatchAll);
      if (catchAll != 0)
        return catchAll;

      int leftOrder = pendingParameter.Order < 0 ? int.MaxValue : pendingParameter.Order;
      int rightOrder = eachPendingParameter.Order < 0 ? int.MaxValue : eachPendingParameter.Order;
      int byOrder = leftOrder.CompareTo(rightOrder);
      return byOrder != 0 ? byOrder : pendingParameter.DeclarationIndex.CompareTo(eachPendingParameter.DeclarationIndex);
    });

    SegmentDefinition[] ordered = new SegmentDefinition[sorted.Count];
    int[] slots = new int[parameters.Count];
    for (int i = 0; i < sorted.Count; i++)
    {
      ordered[i] = segmentsBuilder[sorted[i].SegmentIndex];
      slots[i] = parameters[i].SegmentIndex;
    }

    Array.Sort(slots);
    for (int i = 0; i < slots.Length; i++)
      segmentsBuilder[slots[i]] = ordered[i];
  }

  private static SegmentDefinition? ExtractSegmentFromPropertySymbol
  (
    IPropertySymbol propertySymbol,
    int position,
    Compilation? compilation,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder,
    out int parameterOrder,
    out bool isParameter,
    CancellationToken cancellationToken
  )
  {
    parameterOrder = -1;
    isParameter = false;

    foreach (AttributeData attributeData in propertySymbol.GetAttributes())
    {
      string? attributeName = attributeData.AttributeClass?.Name;

      if (attributeName == ParameterAttributeName || attributeName == $"{ParameterAttributeName}Attribute")
      {
        isParameter = true;
        return ExtractParameterFromAttribute(propertySymbol, attributeData, position, diagnosticsBuilder, out parameterOrder);
      }

      if (attributeName == OptionAttributeName || attributeName == $"{OptionAttributeName}Attribute")
      {
        return ExtractOptionFromAttribute(propertySymbol, attributeData, position, compilation, diagnosticsBuilder, cancellationToken);
      }
    }

    return null;
  }

  private static ParameterDefinition ExtractParameterFromAttribute
  (
    IPropertySymbol propertySymbol,
    AttributeData attributeData,
    int position,
    ImmutableArray<Diagnostic>.Builder diagnosticsBuilder,
    out int order
  )
  {
    string? description = null;
    bool isCatchAll = false;
    bool isRaw = false;
    bool isOptional = propertySymbol.NullableAnnotation == NullableAnnotation.Annotated;
    order = -1;

    foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
    {
      switch (namedArgumentKeyValuePair.Key)
      {
        case "Description":
          description = namedArgumentKeyValuePair.Value.Value as string;
          break;
        case "IsCatchAll":
          isCatchAll = namedArgumentKeyValuePair.Value.Value is true;
          break;
        case "IsRaw":
          isRaw = namedArgumentKeyValuePair.Value.Value is true;
          break;
        case "Order":
          if (namedArgumentKeyValuePair.Value.Value is int orderValue)
            order = orderValue;
          break;
      }
    }

    string typeName = propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string? typeConstraint = GetTypeConstraintFromClrType(typeName);

    return new ParameterDefinition(
      Position: position,
      Name: ParameterSegmentName(attributeData, propertySymbol, diagnosticsBuilder),
      TypeConstraint: typeConstraint,
      Description: description,
      IsOptional: isOptional,
      IsCatchAll: isCatchAll,
      ResolvedClrTypeName: typeName,
      IsRaw: isRaw);
  }

  private static string ParameterSegmentName
  (
    AttributeData attributeData,
    IPropertySymbol propertySymbol,
    ImmutableArray<Diagnostic>.Builder? diagnosticsBuilder
  )
  {
    foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
    {
      if (namedArgumentKeyValuePair.Key == "Name" && namedArgumentKeyValuePair.Value.Value is string name && !string.IsNullOrWhiteSpace(name))
      {
        string trimmed = name.Trim();
        if (!IsValidParameterName(trimmed))
        {
          diagnosticsBuilder?.Add(Diagnostic.Create(
            DiagnosticDescriptors.InvalidParameterNameDiagnosticDescriptor,
            propertySymbol.Locations.FirstOrDefault() ?? Location.None,
            trimmed));
          return propertySymbol.Name.ToLowerInvariant();
        }

        return trimmed.ToLowerInvariant();
      }
    }

    return propertySymbol.Name.ToLowerInvariant();
  }

  private static bool IsValidParameterName(string name)
  {
    if (name.Length == 0)
      return false;

    char first = name[0];
    if (!char.IsLetter(first) && first != '_')
      return false;

    for (int i = 1; i < name.Length; i++)
    {
      char character = name[i];
      if (!char.IsLetterOrDigit(character) && character != '_')
        return false;
    }

    return true;
  }
}
