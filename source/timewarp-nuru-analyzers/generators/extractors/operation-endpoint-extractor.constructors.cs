#region Purpose
// Constructor selection, property classification and attribute helpers for [Operation] endpoints
// (EndpointExtractor partial).
#endregion

#region Design
// IsScalar matches the display name after a nullable reference annotation is removed.
// The annotation is not a different scalar: FileInfo? is FileInfo, and the same holds for
// every reference type in the list (Uri?, Version?, DirectoryInfo?, IPAddress?).
// Nullable value types are Nullable<T> and recurse into the type argument before that match.
// - new() counts as available when every constructor parameter is optional or params; a zero-parameter
//   constructor is tried first.
// - A [NuruRoute] type binds only marked properties; an [Operation] type also derives unmarked ones, except
//   from a [NuruRouteGroup] base.
// - A repeated scalar element's type constraint is read the same way a fluent `{id:int}*` option does (int
//   for int[], null for string[]).
// - A diagnostic uses the attribute location, or the fallback when its syntax is from another compilation.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static bool HasParameterlessConstructor(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.InstanceConstructors.Any(methodSymbol =>
      methodSymbol.Parameters.Length == 0
      && methodSymbol.DeclaredAccessibility == Accessibility.Public);

  private static bool IsDerivableProperty(IPropertySymbol propertySymbol)
  {
    if (propertySymbol.IsStatic || propertySymbol.IsIndexer)
      return false;

    if (propertySymbol.DeclaredAccessibility != Accessibility.Public)
      return false;

    return propertySymbol.SetMethod is { DeclaredAccessibility: Accessibility.Public };
  }

  private static string JsonCapabilityType(ITypeSymbol typeSymbol) =>
    "json " + typeSymbol.ToDisplayString(OmittedGlobalSymbolDisplayFormat);

  private static bool TrySelectConstructorArguments(
    INamedTypeSymbol namedTypeSymbol,
    Compilation compilation,
    Location location,
    bool deriveUnmarked,
    out EquatableArray<string> argumentsEquatableArray,
    out Diagnostic? diagnostic)
  {
    argumentsEquatableArray = default;
    diagnostic = null;
    string? kindReason = namedTypeSymbol switch
    {
      { IsStatic: true } => "it is static. An endpoint must be a concrete class or struct.",
      { IsAbstract: true } => "it is abstract. Put the attribute on a concrete type.",
      { TypeKind: not (TypeKind.Class or TypeKind.Struct) } => "it is not a class or struct.",
      _ => null
    };
    if (kindReason is not null)
    {
      diagnostic = Unconstructable(namedTypeSymbol, location, kindReason);
      return false;
    }

    if (HasCallableParameterlessConstructor(compilation, namedTypeSymbol))
      return true;

    IMethodSymbol? bestMethodSymbol = null;
    List<string>? bestNames = null;
    foreach (IMethodSymbol constructorMethodSymbol in namedTypeSymbol.InstanceConstructors)
    {
      if (!IsAccessibleConstructor(compilation, constructorMethodSymbol))
        continue;

      if (IsCopyConstructor(namedTypeSymbol, constructorMethodSymbol))
        continue;

      if (!ConstructorParametersMatchProperties(namedTypeSymbol, constructorMethodSymbol, deriveUnmarked, out List<string> names))
        continue;

      if (bestMethodSymbol is null || constructorMethodSymbol.Parameters.Length > bestMethodSymbol.Parameters.Length)
      {
        bestMethodSymbol = constructorMethodSymbol;
        bestNames = names;
      }
    }

    if (bestNames is null)
    {
      diagnostic = Unconstructable(
        namedTypeSymbol,
        location,
        "it has no accessible parameterless constructor and no constructor whose parameters all match, ignoring case, public settable properties bound as route parameters or options.");
      return false;
    }

    argumentsEquatableArray = [.. bestNames];
    return true;
  }

  private static Diagnostic Unconstructable(INamedTypeSymbol namedTypeSymbol, Location location, string reason) =>
    Diagnostic.Create(DiagnosticDescriptors.UnconstructableEndpointDiagnosticDescriptor, location, namedTypeSymbol.Name, reason);

  private static bool IsAccessibleConstructor(Compilation compilation, IMethodSymbol constructorMethodSymbol) =>
    constructorMethodSymbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
    && IsAccessibleFrom(compilation, constructorMethodSymbol);

  private static bool HasCallableParameterlessConstructor(Compilation compilation, INamedTypeSymbol namedTypeSymbol) =>
    CallableParameterlessConstructor(compilation, namedTypeSymbol) is not null;

  private static IMethodSymbol? CallableParameterlessConstructor(Compilation compilation, INamedTypeSymbol namedTypeSymbol)
  {
    IMethodSymbol? optionalMethodSymbol = null;
    foreach (IMethodSymbol constructorMethodSymbol in namedTypeSymbol.InstanceConstructors)
    {
      if (!IsAccessibleConstructor(compilation, constructorMethodSymbol))
        continue;

      if (constructorMethodSymbol.Parameters.Length == 0)
        return constructorMethodSymbol;

      if (constructorMethodSymbol.Parameters.All(static parameterSymbol => parameterSymbol.IsOptional || parameterSymbol.IsParams))
        optionalMethodSymbol ??= constructorMethodSymbol;
    }

    return optionalMethodSymbol;
  }

  private static bool IsCopyConstructor(INamedTypeSymbol namedTypeSymbol, IMethodSymbol constructorMethodSymbol) =>
    constructorMethodSymbol.Parameters.Length == 1
    && SymbolEqualityComparer.Default.Equals(constructorMethodSymbol.Parameters[0].Type, namedTypeSymbol);

  private static bool ConstructorParametersMatchProperties(
    INamedTypeSymbol namedTypeSymbol,
    IMethodSymbol constructorMethodSymbol,
    bool deriveUnmarked,
    out List<string> propertyNames)
  {
    propertyNames = [];
    if (constructorMethodSymbol.Parameters.Length == 0)
      return false;

    foreach (IParameterSymbol parameterSymbol in constructorMethodSymbol.Parameters)
    {
      IPropertySymbol? matchPropertySymbol = FindPropertyByName(namedTypeSymbol, parameterSymbol.Name);
      if (matchPropertySymbol is null || !IsConstructorBoundProperty(namedTypeSymbol, matchPropertySymbol, deriveUnmarked))
        return false;

      propertyNames.Add(matchPropertySymbol.Name);
    }

    return true;
  }

  private static bool IsConstructorBoundProperty(INamedTypeSymbol namedTypeSymbol, IPropertySymbol propertySymbol, bool deriveUnmarked)
  {
    if (!IsDerivableProperty(propertySymbol))
      return false;

    if (HasCliMemberAttribute(propertySymbol))
      return true;

    if (!deriveUnmarked)
      return false;

    return SymbolEqualityComparer.Default.Equals(propertySymbol.ContainingType, namedTypeSymbol)
      || !HasNuruRouteGroup(propertySymbol.ContainingType);
  }

  private static IPropertySymbol? FindPropertyByName(INamedTypeSymbol namedTypeSymbol, string name)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol;
         currentNamedTypeSymbol is not null && currentNamedTypeSymbol.SpecialType != SpecialType.System_Object;
         currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (propertySymbol.IsStatic)
          continue;

        if (string.Equals(propertySymbol.Name, name, StringComparison.OrdinalIgnoreCase))
          return propertySymbol;
      }
    }

    return null;
  }

  private static bool HasCliMemberAttribute(IPropertySymbol propertySymbol)
  {
    foreach (AttributeData attributeData in propertySymbol.GetAttributes())
    {
      if (IsMetadataAttribute(attributeData, ParameterAttributeMetadataName)
          || IsMetadataAttribute(attributeData, OptionAttributeMetadataName)
          || IsMetadataAttribute(attributeData, GroupOptionAttributeMetadataName))
      {
        return true;
      }
    }

    return false;
  }

  private static string? DescriptionFromAttribute(IPropertySymbol propertySymbol)
  {
    foreach (AttributeData attributeData in propertySymbol.GetAttributes())
    {
      if (!IsMetadataAttribute(attributeData, DescriptionAttributeMetadataName))
        continue;

      if (attributeData.ConstructorArguments.Length > 0)
        return attributeData.ConstructorArguments[0].Value as string;
    }

    return null;
  }

  private static bool IsJsonMember(ITypeSymbol typeSymbol)
  {
    if (IsScalar(typeSymbol))
      return false;

    if (IsRepeatedOptionType(typeSymbol))
    {
      ITypeSymbol? elementTypeSymbol = ElementType(typeSymbol);
      return elementTypeSymbol is null || !IsScalar(elementTypeSymbol);
    }

    return true;
  }

  private static string? RepeatedElementConstraint(ITypeSymbol typeSymbol)
  {
    ITypeSymbol? elementTypeSymbol = ElementType(typeSymbol);
    if (elementTypeSymbol is null)
      return null;

    return GetTypeConstraintFromClrType(elementTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
  }

  private static bool IsScalar(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is INamedTypeSymbol namedTypeSymbol && namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
      return namedTypeSymbol.TypeArguments.Length == 1 && IsScalar(namedTypeSymbol.TypeArguments[0]);

    if (typeSymbol.TypeKind == TypeKind.Enum)
      return true;

    if (typeSymbol.SpecialType is SpecialType.System_Boolean
        or SpecialType.System_Char
        or SpecialType.System_String
        or SpecialType.System_Byte
        or SpecialType.System_SByte
        or SpecialType.System_Int16
        or SpecialType.System_UInt16
        or SpecialType.System_Int32
        or SpecialType.System_UInt32
        or SpecialType.System_Int64
        or SpecialType.System_UInt64
        or SpecialType.System_Single
        or SpecialType.System_Double
        or SpecialType.System_Decimal
        or SpecialType.System_DateTime)
    {
      return true;
    }

    ITypeSymbol scalarTypeSymbol = typeSymbol;
    if (typeSymbol.IsReferenceType && typeSymbol.NullableAnnotation == NullableAnnotation.Annotated)
      scalarTypeSymbol = typeSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

    string display = scalarTypeSymbol.ToDisplayString();

    return display is "System.DateTimeOffset"
      or "System.DateOnly"
      or "System.TimeOnly"
      or "System.TimeSpan"
      or "System.Guid"
      or "System.Uri"
      or "System.Version"
      or "System.Numerics.BigInteger"
      or "System.IO.FileInfo"
      or "System.IO.DirectoryInfo"
      or "System.Net.IPAddress";
  }

  private static ITypeSymbol? ElementType(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
      return arrayTypeSymbol.ElementType;

    if (typeSymbol is INamedTypeSymbol namedTypeSymbol && namedTypeSymbol.TypeArguments.Length == 1)
      return namedTypeSymbol.TypeArguments[0];

    return null;
  }

  private static bool IsNullableOf(ITypeSymbol typeSymbol, SpecialType specialType) =>
    typeSymbol is INamedTypeSymbol namedTypeSymbol
    && namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
    && namedTypeSymbol.TypeArguments.Length == 1
    && namedTypeSymbol.TypeArguments[0].SpecialType == specialType;

  private static string? NamedString(AttributeData attributeData, string name)
  {
    foreach (KeyValuePair<string, TypedConstant> namedKeyValuePair in attributeData.NamedArguments)
    {
      if (namedKeyValuePair.Key == name)
        return namedKeyValuePair.Value.Value as string;
    }

    return null;
  }

  private static Location AttributeLocation(AttributeData attributeData, Compilation compilation, Location fallbackLocation)
  {
    SyntaxReference? syntaxReference = attributeData.ApplicationSyntaxReference;
    if (syntaxReference is null || !compilation.ContainsSyntaxTree(syntaxReference.SyntaxTree))
      return fallbackLocation;

    return syntaxReference.GetSyntax().GetLocation();
  }
}
