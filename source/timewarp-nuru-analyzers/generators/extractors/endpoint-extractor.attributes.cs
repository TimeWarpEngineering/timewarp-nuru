#region Purpose
// EndpointExtractor partial: [NuruRoute], alias and example attribute extraction and attribute-syntax
// helpers.
#endregion

#region Design
// - Group aliases replace one group's entire prefix (selected by GroupPrefixIndex), so a multi-word group
//   like "git remote" aliased to "gr" yields "gr {pattern}".
// - An [NuruRoute] pattern must be empty or a single literal; anything else is a diagnostic.
// - Aliases use the first attribute; examples allow multiple, so every [NuruRouteExample] is accumulated in
//   source order and entries with a null or empty command are skipped.
// - An example's empty description is normalized to null so help and capabilities see the same absent-vs-
//   present signal.
// - A hint attribute without an argument means true; only an explicit false is false.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class EndpointExtractor
{
  private static ImmutableArray<string> ExtractAndCombineAliases(
    INamedTypeSymbol classNamedTypeSymbol,
    GroupInfo groupInfo,
    string pattern)
  {
    List<string> allAliases = [];

    ImmutableArray<string> directAliases = ExtractNuruRouteAliasAttribute(classNamedTypeSymbol);
    allAliases.AddRange(directAliases);

    if (!groupInfo.GroupAliases.IsDefaultOrEmpty && !groupInfo.GroupPrefixes.IsDefaultOrEmpty)
    {
      ImmutableArray<string> groupPrefixes = groupInfo.GroupPrefixes;

      foreach (GroupAliasDefinition groupAliasDefinition in groupInfo.GroupAliases)
      {
        if (groupAliasDefinition.GroupPrefixIndex < 0 || groupAliasDefinition.GroupPrefixIndex >= groupPrefixes.Length)
          continue;

        string aliasPrefix = string.Join(
          " ",
          groupPrefixes.Select((prefix, index) => index == groupAliasDefinition.GroupPrefixIndex ? groupAliasDefinition.Alias : prefix));

        string fullAliasPattern = string.IsNullOrEmpty(pattern)
          ? aliasPrefix
          : $"{aliasPrefix} {pattern}";

        allAliases.Add(fullAliasPattern);
      }
    }

    return [.. allAliases];
  }

  private static Diagnostic? ValidateRoutePattern(string pattern, Location attributeLocation)
  {
    if (string.IsNullOrEmpty(pattern))
      return null;

    ImmutableArray<SegmentDefinition> segments = PatternStringExtractor.ExtractSegments(pattern);

    if (segments.Length == 1 && segments[0] is LiteralDefinition)
      return null;

    return Diagnostic.Create(
      DiagnosticDescriptors.InvalidNuruRoutePatternDiagnosticDescriptor,
      attributeLocation,
      pattern);
  }

  private static (string? Pattern, string? Description, Location Location) ExtractNuruRouteAttribute(TypeDeclarationSyntax classTypeDeclarationSyntax)
  {
    foreach (AttributeListSyntax attributeListSyntax in classTypeDeclarationSyntax.AttributeLists)
    {
      foreach (AttributeSyntax attributeSyntax in attributeListSyntax.Attributes)
      {
        string? attributeName = GetAttributeName(attributeSyntax);
        if (attributeName != NuruRouteAttributeName && attributeName != $"{NuruRouteAttributeName}Attribute")
          continue;

        string? pattern = ExtractPositionalStringArgument(attributeSyntax, 0);
        string? description = ExtractNamedStringArgument(attributeSyntax, "Description");
        Location location = attributeSyntax.GetLocation();

        return (pattern, description, location);
      }
    }

    return (null, null, Location.None);
  }

  private static ImmutableArray<string> ExtractNuruRouteAliasAttribute(INamedTypeSymbol classNamedTypeSymbol)
  {
    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      string? attributeName = attributeData.AttributeClass?.Name;
      if (attributeName != NuruRouteAliasAttributeName && attributeName != $"{NuruRouteAliasAttributeName}Attribute")
        continue;

      if (attributeData.ConstructorArguments.Length > 0)
      {
        TypedConstant argumentsArrayTypedConstant = attributeData.ConstructorArguments[0];

        List<string> aliases = [];

        if (argumentsArrayTypedConstant.Values.Length > 0)
        {
          foreach (TypedConstant valueTypedConstant in argumentsArrayTypedConstant.Values)
          {
            if (valueTypedConstant.Value is string alias)
              aliases.Add(alias);
          }
        }
        else if (argumentsArrayTypedConstant.Value is string singleAlias)
        {
          aliases.Add(singleAlias);
        }

        return [.. aliases];
      }
    }

    return [];
  }

  private static bool HasAttribute(INamedTypeSymbol classNamedTypeSymbol, string attributeFullName)
  {
    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() == attributeFullName)
        return true;
    }

    return false;
  }

  private static bool? BoolAttributeValue(INamedTypeSymbol classNamedTypeSymbol, string attributeFullName)
  {
    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() != attributeFullName)
        continue;

      return attributeData.ConstructorArguments.Length == 0 || attributeData.ConstructorArguments[0].Value is not false;
    }

    return null;
  }

  private static string? TitleValue(INamedTypeSymbol classNamedTypeSymbol, bool hasOperation)
  {
    if (!hasOperation)
      return StringAttributeValue(classNamedTypeSymbol, DisplayNameAttributeFullName);

    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (!IsMetadataAttribute(attributeData, OperationAttributeMetadataName))
        continue;

      string? title = NamedString(attributeData, "Title");
      return string.IsNullOrWhiteSpace(title) ? null : title;
    }

    return null;
  }

  private static string? StringAttributeValue(INamedTypeSymbol classNamedTypeSymbol, string attributeFullName)
  {
    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() != attributeFullName)
        continue;

      return attributeData.ConstructorArguments.Length > 0 && attributeData.ConstructorArguments[0].Value is string text
        && !string.IsNullOrWhiteSpace(text)
        ? text
        : null;
    }

    return null;
  }

  private static ImmutableArray<ExampleDefinition> ExtractNuruRouteExampleAttributes(INamedTypeSymbol classNamedTypeSymbol)
  {
    List<ExampleDefinition> examples = [];

    foreach (AttributeData attributeData in classNamedTypeSymbol.GetAttributes())
    {
      string? attributeName = attributeData.AttributeClass?.Name;
      if (attributeName != NuruRouteExampleAttributeName && attributeName != $"{NuruRouteExampleAttributeName}Attribute")
        continue;

      if (attributeData.ConstructorArguments.Length == 0 ||
          attributeData.ConstructorArguments[0].Value is not string command ||
          string.IsNullOrEmpty(command))
      {
        continue;
      }

      string? description = null;
      foreach (KeyValuePair<string, TypedConstant> namedArgumentKeyValuePair in attributeData.NamedArguments)
      {
        if (namedArgumentKeyValuePair.Key == "Description")
        {
          description = namedArgumentKeyValuePair.Value.Value as string;
        }
      }

      if (string.IsNullOrEmpty(description))
        description = null;

      examples.Add(new ExampleDefinition(command, description));
    }

    return [.. examples];
  }

  private static string? GetAttributeName(AttributeSyntax attributeSyntax)
  {
    return attributeSyntax.Name switch
    {
      IdentifierNameSyntax identifierNameSyntax => identifierNameSyntax.Identifier.Text,
      QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Right.Identifier.Text,
      _ => null
    };
  }

  private static string? ExtractPositionalStringArgument(AttributeSyntax attributeSyntax, int index)
  {
    AttributeArgumentListSyntax? attributeArgumentListSyntax = attributeSyntax.ArgumentList;
    if (attributeArgumentListSyntax is null || attributeArgumentListSyntax.Arguments.Count <= index)
      return null;

    AttributeArgumentSyntax attributeArgumentSyntax = attributeArgumentListSyntax.Arguments[index];

    if (attributeArgumentSyntax.NameEquals is not null || attributeArgumentSyntax.NameColon is not null)
      return null;

    return attributeArgumentSyntax.Expression switch
    {
      LiteralExpressionSyntax literalExpressionSyntax when literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression)
        => literalExpressionSyntax.Token.ValueText,
      _ => null
    };
  }

  private static string? ExtractNamedStringArgument(AttributeSyntax attributeSyntax, string name)
  {
    AttributeArgumentListSyntax? attributeArgumentListSyntax = attributeSyntax.ArgumentList;
    if (attributeArgumentListSyntax is null)
      return null;

    foreach (AttributeArgumentSyntax attributeArgumentSyntax in attributeArgumentListSyntax.Arguments)
    {
      if (attributeArgumentSyntax.NameEquals?.Name.Identifier.Text == name)
      {
        return attributeArgumentSyntax.Expression switch
        {
          LiteralExpressionSyntax literalExpressionSyntax when literalExpressionSyntax.IsKind(SyntaxKind.StringLiteralExpression)
            => literalExpressionSyntax.Token.ValueText,
          _ => null
        };
      }
    }

    return null;
  }
}
