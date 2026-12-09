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
    INamedTypeSymbol classSymbol,
    GroupInfo groupInfo,
    string pattern)
  {
    List<string> allAliases = [];

    ImmutableArray<string> directAliases = ExtractNuruRouteAliasAttribute(classSymbol);
    allAliases.AddRange(directAliases);

    if (!groupInfo.GroupAliases.IsDefaultOrEmpty && !groupInfo.GroupPrefixes.IsDefaultOrEmpty)
    {
      ImmutableArray<string> groupPrefixes = groupInfo.GroupPrefixes;

      foreach (GroupAliasDefinition groupAlias in groupInfo.GroupAliases)
      {
        if (groupAlias.GroupPrefixIndex < 0 || groupAlias.GroupPrefixIndex >= groupPrefixes.Length)
          continue;

        string aliasPrefix = string.Join(
          " ",
          groupPrefixes.Select((prefix, index) => index == groupAlias.GroupPrefixIndex ? groupAlias.Alias : prefix));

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
      DiagnosticDescriptors.InvalidNuruRoutePattern,
      attributeLocation,
      pattern);
  }

  private static (string? Pattern, string? Description, Location Location) ExtractNuruRouteAttribute(TypeDeclarationSyntax classDeclaration)
  {
    foreach (AttributeListSyntax attributeList in classDeclaration.AttributeLists)
    {
      foreach (AttributeSyntax attribute in attributeList.Attributes)
      {
        string? attributeName = GetAttributeName(attribute);
        if (attributeName != NuruRouteAttributeName && attributeName != $"{NuruRouteAttributeName}Attribute")
          continue;

        string? pattern = ExtractPositionalStringArgument(attribute, 0);
        string? description = ExtractNamedStringArgument(attribute, "Description");
        Location location = attribute.GetLocation();

        return (pattern, description, location);
      }
    }

    return (null, null, Location.None);
  }

  private static ImmutableArray<string> ExtractNuruRouteAliasAttribute(INamedTypeSymbol classSymbol)
  {
    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      string? attributeName = attribute.AttributeClass?.Name;
      if (attributeName != NuruRouteAliasAttributeName && attributeName != $"{NuruRouteAliasAttributeName}Attribute")
        continue;

      if (attribute.ConstructorArguments.Length > 0)
      {
        TypedConstant argsArray = attribute.ConstructorArguments[0];

        List<string> aliases = [];

        if (argsArray.Values.Length > 0)
        {
          foreach (TypedConstant value in argsArray.Values)
          {
            if (value.Value is string alias)
              aliases.Add(alias);
          }
        }
        else if (argsArray.Value is string singleAlias)
        {
          aliases.Add(singleAlias);
        }

        return [.. aliases];
      }
    }

    return [];
  }

  private static bool HasAttribute(INamedTypeSymbol classSymbol, string attributeFullName)
  {
    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      if (attribute.AttributeClass?.ToDisplayString() == attributeFullName)
        return true;
    }

    return false;
  }

  private static bool? BoolAttributeValue(INamedTypeSymbol classSymbol, string attributeFullName)
  {
    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      if (attribute.AttributeClass?.ToDisplayString() != attributeFullName)
        continue;

      return attribute.ConstructorArguments.Length == 0 || attribute.ConstructorArguments[0].Value is not false;
    }

    return null;
  }

  private static string? TitleValue(INamedTypeSymbol classSymbol, bool hasOperation)
  {
    if (!hasOperation)
      return StringAttributeValue(classSymbol, DisplayNameAttributeFullName);

    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      if (!IsMetadataAttribute(attribute, OperationAttributeMetadataName))
        continue;

      string? title = NamedString(attribute, "Title");
      return string.IsNullOrWhiteSpace(title) ? null : title;
    }

    return null;
  }

  private static string? StringAttributeValue(INamedTypeSymbol classSymbol, string attributeFullName)
  {
    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      if (attribute.AttributeClass?.ToDisplayString() != attributeFullName)
        continue;

      return attribute.ConstructorArguments.Length > 0 && attribute.ConstructorArguments[0].Value is string text
        && !string.IsNullOrWhiteSpace(text)
        ? text
        : null;
    }

    return null;
  }

  private static ImmutableArray<ExampleDefinition> ExtractNuruRouteExampleAttributes(INamedTypeSymbol classSymbol)
  {
    List<ExampleDefinition> examples = [];

    foreach (AttributeData attribute in classSymbol.GetAttributes())
    {
      string? attributeName = attribute.AttributeClass?.Name;
      if (attributeName != NuruRouteExampleAttributeName && attributeName != $"{NuruRouteExampleAttributeName}Attribute")
        continue;

      if (attribute.ConstructorArguments.Length == 0 ||
          attribute.ConstructorArguments[0].Value is not string command ||
          string.IsNullOrEmpty(command))
      {
        continue;
      }

      string? description = null;
      foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
      {
        if (namedArg.Key == "Description")
        {
          description = namedArg.Value.Value as string;
        }
      }

      if (string.IsNullOrEmpty(description))
        description = null;

      examples.Add(new ExampleDefinition(command, description));
    }

    return [.. examples];
  }

  private static string? GetAttributeName(AttributeSyntax attribute)
  {
    return attribute.Name switch
    {
      IdentifierNameSyntax identifier => identifier.Identifier.Text,
      QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
      _ => null
    };
  }

  private static string? ExtractPositionalStringArgument(AttributeSyntax attribute, int index)
  {
    AttributeArgumentListSyntax? args = attribute.ArgumentList;
    if (args is null || args.Arguments.Count <= index)
      return null;

    AttributeArgumentSyntax arg = args.Arguments[index];

    if (arg.NameEquals is not null || arg.NameColon is not null)
      return null;

    return arg.Expression switch
    {
      LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
        => literal.Token.ValueText,
      _ => null
    };
  }

  private static string? ExtractNamedStringArgument(AttributeSyntax attribute, string name)
  {
    AttributeArgumentListSyntax? args = attribute.ArgumentList;
    if (args is null)
      return null;

    foreach (AttributeArgumentSyntax arg in args.Arguments)
    {
      if (arg.NameEquals?.Name.Identifier.Text == name)
      {
        return arg.Expression switch
        {
          LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
            => literal.Token.ValueText,
          _ => null
        };
      }
    }

    return null;
  }
}
