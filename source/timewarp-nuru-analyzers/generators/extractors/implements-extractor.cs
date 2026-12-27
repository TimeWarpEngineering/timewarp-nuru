#region Purpose
// Extracts interface implementation information from .Implements<T>(x => ...) expressions.
#endregion

#region Design
// - Property assignments are read from both simple and parenthesized lambdas, in expression or block form;
//   the left side must be `x.PropertyName` and the right side is kept as source text.
// - A property's type is resolved from the property symbol, then candidate symbols, then the left-side
//   expression type, and finally by walking up to the Implements<T> call and finding the property on the
//   interface.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class ImplementsExtractor
{
  public static InterfaceImplementationDefinition? Extract(
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken)
  {
    string? filterTypeName = ExtractGenericTypeArgument(invocationExpressionSyntax, semanticModel);
    if (filterTypeName is null)
      return null;

    ArgumentListSyntax? argumentListSyntax = invocationExpressionSyntax.ArgumentList;
    if (argumentListSyntax is null || argumentListSyntax.Arguments.Count == 0)
      return null;

    ExpressionSyntax argumentExpressionSyntax = argumentListSyntax.Arguments[0].Expression;

    ImmutableArray<PropertyAssignment> properties = ExtractPropertyAssignments(argumentExpressionSyntax, semanticModel, cancellationToken);

    return new InterfaceImplementationDefinition(filterTypeName, properties);
  }

  private static string? ExtractGenericTypeArgument(
    InvocationExpressionSyntax invocationExpressionSyntax,
    SemanticModel semanticModel)
  {
    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    if (memberAccessExpressionSyntax.Name is not GenericNameSyntax genericNameSyntax)
      return null;

    TypeArgumentListSyntax? typeArgumentListSyntax = genericNameSyntax.TypeArgumentList;
    if (typeArgumentListSyntax is null || typeArgumentListSyntax.Arguments.Count == 0)
      return null;

    TypeSyntax argumentTypeSyntax = typeArgumentListSyntax.Arguments[0];
    ITypeSymbol? typeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, argumentTypeSyntax);
    if (typeSymbol is null)
      return null;

    return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static ImmutableArray<PropertyAssignment> ExtractPropertyAssignments(
    ExpressionSyntax expressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken)
  {
    ImmutableArray<PropertyAssignment>.Builder propertiesBuilder = ImmutableArray.CreateBuilder<PropertyAssignment>();

    switch (expressionSyntax)
    {
      case SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax:
        ExtractFromBody(simpleLambdaExpressionSyntax.Body, semanticModel, propertiesBuilder, cancellationToken);
        break;

      case ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax:
        ExtractFromBody(parenthesizedLambdaExpressionSyntax.Body, semanticModel, propertiesBuilder, cancellationToken);
        break;
    }

    return propertiesBuilder.ToImmutable();
  }

  private static void ExtractFromBody(
    RoslynSyntaxNode bodySyntaxNode,
    SemanticModel semanticModel,
    ImmutableArray<PropertyAssignment>.Builder propertiesBuilder,
    CancellationToken cancellationToken)
  {
    switch (bodySyntaxNode)
    {
      case AssignmentExpressionSyntax assignmentExpressionSyntax:
        PropertyAssignment? propertyAssignment = ExtractSingleAssignment(assignmentExpressionSyntax, semanticModel, cancellationToken);
        if (propertyAssignment is not null)
          propertiesBuilder.Add(propertyAssignment);

        break;

      case BlockSyntax blockSyntax:
        foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
        {
          if (statementSyntax is ExpressionStatementSyntax expressionStatementSyntax &&
              expressionStatementSyntax.Expression is AssignmentExpressionSyntax blockAssignmentExpressionSyntax)
          {
            PropertyAssignment? blockPropertyAssignment = ExtractSingleAssignment(blockAssignmentExpressionSyntax, semanticModel, cancellationToken);
            if (blockPropertyAssignment is not null)
              propertiesBuilder.Add(blockPropertyAssignment);
          }
        }

        break;
    }
  }

  private static PropertyAssignment? ExtractSingleAssignment(
    AssignmentExpressionSyntax assignmentExpressionSyntax,
    SemanticModel semanticModel,
    CancellationToken cancellationToken)
  {
    if (assignmentExpressionSyntax.Left is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    string propertyName = memberAccessExpressionSyntax.Name.Identifier.Text;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccessExpressionSyntax, cancellationToken);
    string propertyType = GetPropertyType(symbolInfo, memberAccessExpressionSyntax, semanticModel);

    string valueExpression = LambdaBodyQualifier.Qualify(assignmentExpressionSyntax.Right, semanticModel, cancellationToken).Trim();

    return new PropertyAssignment(propertyName, propertyType, valueExpression);
  }

  private static string GetPropertyType(
    SymbolInfo symbolInfo,
    MemberAccessExpressionSyntax memberAccessExpressionSyntax,
    SemanticModel semanticModel)
  {
    if (symbolInfo.Symbol is IPropertySymbol propertySymbol)
      return propertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IPropertySymbol candidatePropertySymbol)
    {
      return candidatePropertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    TypeInfo typeInfo = semanticModel.GetTypeInfo(memberAccessExpressionSyntax);
    if (typeInfo.Type is not null)
      return typeInfo.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (memberAccessExpressionSyntax.Expression is IdentifierNameSyntax)
    {
      RoslynSyntaxNode? currentSyntaxNode = memberAccessExpressionSyntax.Parent;
      while (currentSyntaxNode is not null)
      {
        if (currentSyntaxNode is InvocationExpressionSyntax invocationExpressionSyntax)
        {
          if (invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax methodMemberAccessExpressionSyntax &&
              methodMemberAccessExpressionSyntax.Name is GenericNameSyntax genericNameSyntax &&
              genericNameSyntax.Identifier.Text == "Implements" &&
              genericNameSyntax.TypeArgumentList.Arguments.Count > 0)
          {
            TypeSyntax interfaceTypeSyntax = genericNameSyntax.TypeArgumentList.Arguments[0];
            ITypeSymbol? interfaceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, interfaceTypeSyntax);

            if (interfaceTypeSymbol is INamedTypeSymbol interfaceNamedTypeSymbol)
            {
              string propertyName = memberAccessExpressionSyntax.Name.Identifier.Text;
              foreach (ISymbol memberSymbol in interfaceNamedTypeSymbol.GetMembers(propertyName))
              {
                if (memberSymbol is IPropertySymbol interfacePropertySymbol)
                  return interfacePropertySymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
              }
            }
          }

          break;
        }

        currentSyntaxNode = currentSyntaxNode.Parent;
      }
    }

    return "object";
  }
}
