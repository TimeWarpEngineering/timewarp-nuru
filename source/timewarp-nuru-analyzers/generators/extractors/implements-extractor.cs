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
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel)
  {
    string? filterTypeName = ExtractGenericTypeArgument(invocation, semanticModel);
    if (filterTypeName is null)
      return null;

    ArgumentListSyntax? args = invocation.ArgumentList;
    if (args is null || args.Arguments.Count == 0)
      return null;

    ExpressionSyntax argExpr = args.Arguments[0].Expression;

    ImmutableArray<PropertyAssignment> properties = ExtractPropertyAssignments(argExpr, semanticModel);

    return new InterfaceImplementationDefinition(filterTypeName, properties);
  }

  private static string? ExtractGenericTypeArgument(
    InvocationExpressionSyntax invocation,
    SemanticModel semanticModel)
  {
    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
      return null;

    if (memberAccess.Name is not GenericNameSyntax genericName)
      return null;

    TypeArgumentListSyntax? typeArgs = genericName.TypeArgumentList;
    if (typeArgs is null || typeArgs.Arguments.Count == 0)
      return null;

    TypeSyntax typeArg = typeArgs.Arguments[0];
    ITypeSymbol? typeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, typeArg);
    if (typeSymbol is null)
      return null;

    return typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static ImmutableArray<PropertyAssignment> ExtractPropertyAssignments(
    ExpressionSyntax expression,
    SemanticModel semanticModel)
  {
    ImmutableArray<PropertyAssignment>.Builder properties = ImmutableArray.CreateBuilder<PropertyAssignment>();

    switch (expression)
    {
      case SimpleLambdaExpressionSyntax simpleLambda:
        ExtractFromBody(simpleLambda.Body, semanticModel, properties);
        break;

      case ParenthesizedLambdaExpressionSyntax parenLambda:
        ExtractFromBody(parenLambda.Body, semanticModel, properties);
        break;
    }

    return properties.ToImmutable();
  }

  private static void ExtractFromBody(
    RoslynSyntaxNode body,
    SemanticModel semanticModel,
    ImmutableArray<PropertyAssignment>.Builder properties)
  {
    switch (body)
    {
      case AssignmentExpressionSyntax assignment:
        PropertyAssignment? prop = ExtractSingleAssignment(assignment, semanticModel);
        if (prop is not null)
          properties.Add(prop);

        break;

      case BlockSyntax block:
        foreach (StatementSyntax statement in block.Statements)
        {
          if (statement is ExpressionStatementSyntax exprStmt &&
              exprStmt.Expression is AssignmentExpressionSyntax blockAssignment)
          {
            PropertyAssignment? blockProp = ExtractSingleAssignment(blockAssignment, semanticModel);
            if (blockProp is not null)
              properties.Add(blockProp);
          }
        }

        break;
    }
  }

  private static PropertyAssignment? ExtractSingleAssignment(
    AssignmentExpressionSyntax assignment,
    SemanticModel semanticModel)
  {
    if (assignment.Left is not MemberAccessExpressionSyntax memberAccess)
      return null;

    string propertyName = memberAccess.Name.Identifier.Text;

    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccess);
    string propertyType = GetPropertyType(symbolInfo, memberAccess, semanticModel);

    string valueExpression = assignment.Right.ToFullString().Trim();

    return new PropertyAssignment(propertyName, propertyType, valueExpression);
  }

  private static string GetPropertyType(
    SymbolInfo symbolInfo,
    MemberAccessExpressionSyntax memberAccess,
    SemanticModel semanticModel)
  {
    if (symbolInfo.Symbol is IPropertySymbol prop)
      return prop.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (symbolInfo.CandidateSymbols.Length > 0 &&
        symbolInfo.CandidateSymbols[0] is IPropertySymbol candidateProp)
    {
      return candidateProp.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    TypeInfo typeInfo = semanticModel.GetTypeInfo(memberAccess);
    if (typeInfo.Type is not null)
      return typeInfo.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    if (memberAccess.Expression is IdentifierNameSyntax)
    {
      RoslynSyntaxNode? current = memberAccess.Parent;
      while (current is not null)
      {
        if (current is InvocationExpressionSyntax invocation)
        {
          if (invocation.Expression is MemberAccessExpressionSyntax methodAccess &&
              methodAccess.Name is GenericNameSyntax genericName &&
              genericName.Identifier.Text == "Implements" &&
              genericName.TypeArgumentList.Arguments.Count > 0)
          {
            TypeSyntax interfaceTypeSyntax = genericName.TypeArgumentList.Arguments[0];
            ITypeSymbol? interfaceTypeSymbol = TypeSyntaxResolver.ResolveType(semanticModel, interfaceTypeSyntax);

            if (interfaceTypeSymbol is INamedTypeSymbol interfaceType)
            {
              string propertyName = memberAccess.Name.Identifier.Text;
              foreach (ISymbol member in interfaceType.GetMembers(propertyName))
              {
                if (member is IPropertySymbol interfaceProp)
                  return interfaceProp.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
              }
            }
          }

          break;
        }

        current = current.Parent;
      }
    }

    return "object";
  }
}
