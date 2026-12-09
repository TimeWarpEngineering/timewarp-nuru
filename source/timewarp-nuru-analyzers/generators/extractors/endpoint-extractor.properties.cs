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
  private static string InferMessageType(INamedTypeSymbol classSymbol)
  {
    bool isCommand = false;
    bool isIdempotent = false;

    foreach (INamedTypeSymbol iface in classSymbol.AllInterfaces)
    {
      if (!IsMediatorInterface(iface))
        continue;

      switch (iface.Name)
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

  private static bool IsMediatorInterface(INamedTypeSymbol iface) =>
    iface.ContainingNamespace?.ToDisplayString() == MediatorNamespace;

  private static ImmutableArray<SegmentDefinition> ExtractSegmentsFromProperties
  (
    INamedTypeSymbol classSymbol,
    Compilation compilation,
    ImmutableArray<Diagnostic>.Builder diagnostics,
    bool deriveUnmarkedMembers,
    CancellationToken cancellationToken
  )
  {
    ImmutableArray<SegmentDefinition>.Builder segments = ImmutableArray.CreateBuilder<SegmentDefinition>();
    List<PendingParameter> pendingParameters = [];
    int position = 100;
    int declarationIndex = 0;

    HashSet<string> seenPropertyNames = [with(StringComparer.Ordinal)];

    foreach (IPropertySymbol propertySymbol in classSymbol.GetMembers().OfType<IPropertySymbol>())
    {
      seenPropertyNames.Add(propertySymbol.Name);
      SegmentDefinition? segment = ExtractSegmentFromPropertySymbol(
        propertySymbol,
        position++,
        compilation,
        diagnostics,
        out int parameterOrder,
        out bool isParameter,
        cancellationToken);
      if (segment is null && deriveUnmarkedMembers)
        segment = TryDeriveSegment(propertySymbol, position - 1, compilation, cancellationToken);
      if (segment is null)
        continue;

      if (isParameter)
      {
        pendingParameters.Add(new PendingParameter(
          segments.Count,
          parameterOrder,
          declarationIndex,
          segment is ParameterDefinition { IsCatchAll: true },
          propertySymbol.Name,
          propertySymbol.Locations.FirstOrDefault() ?? Location.None));
        declarationIndex++;
      }

      segments.Add(segment);
    }

    if (deriveUnmarkedMembers)
    {
      for (INamedTypeSymbol? baseType = classSymbol.BaseType;
           baseType is not null && baseType.SpecialType != SpecialType.System_Object;
           baseType = baseType.BaseType)
      {
        if (HasNuruRouteGroup(baseType))
          continue;

        foreach (IPropertySymbol propertySymbol in baseType.GetMembers().OfType<IPropertySymbol>())
        {
          if (!seenPropertyNames.Add(propertySymbol.Name))
            continue;

          SegmentDefinition? inherited = TryDeriveSegment(
            propertySymbol,
            position,
            compilation,
            cancellationToken);
          if (inherited is null)
            continue;

          segments.Add(inherited);
          position++;
        }
      }
    }

    ImmutableArray<SegmentDefinition> groupOptions = ExtractGroupOptionsFromBaseClasses(
      classSymbol,
      compilation,
      position,
      cancellationToken);
    segments.AddRange(groupOptions);

    ReportMissingParameterOrder(pendingParameters, diagnostics);
    ReorderParametersByOrder(segments, pendingParameters);
    ReportRawCatchAllNotAlone(classSymbol, segments, diagnostics);
    return segments.ToImmutable();
  }

  private static void ReportRawCatchAllNotAlone(
    INamedTypeSymbol classSymbol,
    ImmutableArray<SegmentDefinition>.Builder segments,
    ImmutableArray<Diagnostic>.Builder diagnostics)
  {
    List<ParameterDefinition> parameters = [];
    bool hasOption = false;
    bool hasEndOfOptions = false;
    foreach (SegmentDefinition segment in segments)
    {
      switch (segment)
      {
        case ParameterDefinition parameter:
          parameters.Add(parameter);
          break;
        case OptionDefinition:
          hasOption = true;
          break;
        case EndOfOptionsSeparatorDefinition:
          hasEndOfOptions = true;
          break;
      }
    }

    foreach (ParameterDefinition raw in parameters)
    {
      if (!raw.IsRaw)
        continue;

      if (parameters.Count == 1 && !hasOption && !hasEndOfOptions && !raw.HasTypeConstraint && raw.IsCatchAll)
        continue;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.RawCatchAllNotAlone,
        LocationForRawParameter(classSymbol, raw.Name),
        raw.Name));
    }
  }

  private static Location LocationForRawParameter(INamedTypeSymbol classSymbol, string parameterName)
  {
    foreach (IPropertySymbol property in classSymbol.GetMembers().OfType<IPropertySymbol>())
    {
      if (string.Equals(property.Name, parameterName, StringComparison.OrdinalIgnoreCase))
        return property.Locations.FirstOrDefault() ?? Location.None;
    }

    return classSymbol.Locations.FirstOrDefault() ?? Location.None;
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
    ImmutableArray<Diagnostic>.Builder diagnostics)
  {
    if (parameters.Count < 2)
      return;

    foreach (PendingParameter parameter in parameters)
    {
      if (parameter.Order >= 0)
        continue;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.MultipleParametersRequireOrder,
        parameter.Location,
        parameter.PropertyName));
    }
  }

  private static void ReorderParametersByOrder(
    ImmutableArray<SegmentDefinition>.Builder segments,
    List<PendingParameter> parameters)
  {
    if (parameters.Count < 2)
      return;

    List<PendingParameter> sorted = [.. parameters];
    sorted.Sort(static (left, right) =>
    {
      int catchAll = left.IsCatchAll.CompareTo(right.IsCatchAll);
      if (catchAll != 0)
        return catchAll;

      int leftOrder = left.Order < 0 ? int.MaxValue : left.Order;
      int rightOrder = right.Order < 0 ? int.MaxValue : right.Order;
      int byOrder = leftOrder.CompareTo(rightOrder);
      return byOrder != 0 ? byOrder : left.DeclarationIndex.CompareTo(right.DeclarationIndex);
    });

    SegmentDefinition[] ordered = new SegmentDefinition[sorted.Count];
    int[] slots = new int[parameters.Count];
    for (int i = 0; i < sorted.Count; i++)
    {
      ordered[i] = segments[sorted[i].SegmentIndex];
      slots[i] = parameters[i].SegmentIndex;
    }

    Array.Sort(slots);
    for (int i = 0; i < slots.Length; i++)
      segments[slots[i]] = ordered[i];
  }

  private static SegmentDefinition? ExtractSegmentFromPropertySymbol
  (
    IPropertySymbol propertySymbol,
    int position,
    Compilation? compilation,
    ImmutableArray<Diagnostic>.Builder diagnostics,
    out int parameterOrder,
    out bool isParameter,
    CancellationToken cancellationToken
  )
  {
    parameterOrder = -1;
    isParameter = false;

    foreach (AttributeData attribute in propertySymbol.GetAttributes())
    {
      string? attributeName = attribute.AttributeClass?.Name;

      if (attributeName == ParameterAttributeName || attributeName == $"{ParameterAttributeName}Attribute")
      {
        isParameter = true;
        return ExtractParameterFromAttribute(propertySymbol, attribute, position, diagnostics, out parameterOrder);
      }

      if (attributeName == OptionAttributeName || attributeName == $"{OptionAttributeName}Attribute")
      {
        return ExtractOptionFromAttribute(propertySymbol, attribute, position, compilation, diagnostics, cancellationToken);
      }
    }

    return null;
  }

  private static ParameterDefinition ExtractParameterFromAttribute
  (
    IPropertySymbol property,
    AttributeData attribute,
    int position,
    ImmutableArray<Diagnostic>.Builder diagnostics,
    out int order
  )
  {
    string? description = null;
    bool isCatchAll = false;
    bool isRaw = false;
    bool isOptional = property.NullableAnnotation == NullableAnnotation.Annotated;
    order = -1;

    foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
    {
      switch (namedArg.Key)
      {
        case "Description":
          description = namedArg.Value.Value as string;
          break;
        case "IsCatchAll":
          isCatchAll = namedArg.Value.Value is true;
          break;
        case "IsRaw":
          isRaw = namedArg.Value.Value is true;
          break;
        case "Order":
          if (namedArg.Value.Value is int orderValue)
            order = orderValue;
          break;
      }
    }

    string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string? typeConstraint = GetTypeConstraintFromClrType(typeName);

    return new ParameterDefinition(
      Position: position,
      Name: ParameterSegmentName(attribute, property, diagnostics),
      TypeConstraint: typeConstraint,
      Description: description,
      IsOptional: isOptional,
      IsCatchAll: isCatchAll,
      ResolvedClrTypeName: typeName,
      IsRaw: isRaw);
  }

  private static string ParameterSegmentName
  (
    AttributeData attribute,
    IPropertySymbol property,
    ImmutableArray<Diagnostic>.Builder? diagnostics
  )
  {
    foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
    {
      if (namedArg.Key == "Name" && namedArg.Value.Value is string name && !string.IsNullOrWhiteSpace(name))
      {
        string trimmed = name.Trim();
        if (!IsValidParameterName(trimmed))
        {
          diagnostics?.Add(Diagnostic.Create(
            DiagnosticDescriptors.InvalidParameterName,
            property.Locations.FirstOrDefault() ?? Location.None,
            trimmed));
          return property.Name.ToLowerInvariant();
        }

        return trimmed.ToLowerInvariant();
      }
    }

    return property.Name.ToLowerInvariant();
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
