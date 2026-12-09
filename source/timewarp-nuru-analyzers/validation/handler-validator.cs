#region Purpose
// Detects unsupported handler patterns (NURU_H001-H006) on the generator model.
#endregion

#region Design
// This validator checks for:
// - NURU_H001: Instance methods (not supported for code generation)
// - NURU_H002: Lambdas with closures (captured variables)
// - NURU_H003: Unsupported expression types
// - NURU_H004: Private methods not accessible from generated code
// - NURU_H006: Discard parameters in lambdas
//
// This replaces the syntax-level NuruHandlerAnalyzer with model-level validation
// that integrates with the unified NuruAnalyzer.
// - Closure detection walks DescendantNodesAndSelf, not DescendantNodes, so a body that is a single
//   identifier such as `() => capturedLocal` is checked; DescendantNodes excludes the body node itself and
//   silently missed that capture.
// - An identifier is not a capture when it is the right side of a member access, the name of a conditional
//   access, a named argument or property-pattern name, a NameEquals name (anonymous type member, attribute
//   argument), or the target of an object-initializer assignment.
// - Locals and parameters declared inside the handler (its own parameters, nested lambda parameters, pattern,
//   out and foreach variables) are not captures; containment is decided by symbol, not by name.
// - Instance field or property access through the implicit `this` counts as a closure; static members, types,
//   namespaces and methods do not.
// - When symbol resolution fails for a lambda identifier, it is conservatively treated as a closure. For
//   method group and member access handlers an unresolvable symbol is left to the source generator.
// - A bare identifier that names an instance member of the enclosing type is rejected as an instance method,
//   the same as the member-access path (NURU_H001).
// - Private static methods are rejected because generated code cannot call them.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static class HandlerValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    ExpressionSyntax handlerExpressionSyntax,
    SemanticModel semanticModel,
    Location location)
  {
    List<Diagnostic> diagnostics = [];

    switch (handlerExpressionSyntax)
    {
      case ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax:
        ValidateLambdaHandler(parenthesizedLambdaExpressionSyntax, semanticModel, location, diagnostics);
        break;

      case SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax:
        ValidateLambdaHandler(simpleLambdaExpressionSyntax, semanticModel, location, diagnostics);
        break;

      case AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax:
        ValidateAnonymousMethodHandler(anonymousMethodExpressionSyntax, semanticModel, location, diagnostics);
        break;

      case IdentifierNameSyntax identifierNameSyntax:
        ValidateMethodGroupHandler(identifierNameSyntax, semanticModel, location, diagnostics);
        break;

      case MemberAccessExpressionSyntax memberAccessExpressionSyntax:
        ValidateMemberAccessHandler(memberAccessExpressionSyntax, semanticModel, location, diagnostics);
        break;

      default:
        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.UnsupportedHandlerExpressionDiagnosticDescriptor,
          location,
          handlerExpressionSyntax.Kind().ToString()));
        break;
    }

    return [.. diagnostics];
  }

  private static void ValidateAnonymousMethodHandler(
    AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    if (anonymousMethodExpressionSyntax.ParameterList is not null)
    {
      foreach (Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax parameterSyntax in anonymousMethodExpressionSyntax.ParameterList.Parameters)
      {
        if (parameterSyntax.Identifier.Text == "_")
        {
          diagnostics.Add(Diagnostic.Create(
            DiagnosticDescriptors.DiscardParameterNotSupportedDiagnosticDescriptor,
            location));
          return;
        }
      }
    }

    List<string> capturedVariables = DetectAnonymousMethodClosures(anonymousMethodExpressionSyntax, semanticModel);

    if (capturedVariables.Count > 0)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ClosureNotAllowedDiagnosticDescriptor,
        location,
        string.Join(", ", capturedVariables)));
    }
  }

  private static void ValidateLambdaHandler(
    LambdaExpressionSyntax lambdaExpressionSyntax,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    if (HasDiscardParameters(lambdaExpressionSyntax))
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.DiscardParameterNotSupportedDiagnosticDescriptor,
        location));
      return;
    }

    List<string> capturedVariables = DetectClosures(lambdaExpressionSyntax, semanticModel);

    if (capturedVariables.Count > 0)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ClosureNotAllowedDiagnosticDescriptor,
        location,
        string.Join(", ", capturedVariables)));
    }
  }

  private static bool HasDiscardParameters(LambdaExpressionSyntax lambdaExpressionSyntax)
  {
    switch (lambdaExpressionSyntax)
    {
      case SimpleLambdaExpressionSyntax simpleLambdaExpressionSyntax:
        return simpleLambdaExpressionSyntax.Parameter.Identifier.Text == "_";

      case ParenthesizedLambdaExpressionSyntax parenthesizedLambdaExpressionSyntax:
        foreach (Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax parameterSyntax in parenthesizedLambdaExpressionSyntax.ParameterList.Parameters)
        {
          if (parameterSyntax.Identifier.Text == "_")
            return true;
        }

        return false;

      default:
        return false;
    }
  }

  private static void ValidateMethodGroupHandler(
    IdentifierNameSyntax identifierNameSyntax,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifierNameSyntax);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
    {
      return;
    }

    if (!methodSymbol.IsStatic)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InstanceMethodNotSupportedDiagnosticDescriptor,
        location,
        methodSymbol.Name));
    }
    else if (methodSymbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.PrivateMethodNotAccessibleDiagnosticDescriptor,
        location,
        methodSymbol.Name));
    }
  }

  private static void ValidateMemberAccessHandler(
    MemberAccessExpressionSyntax memberAccessExpressionSyntax,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccessExpressionSyntax);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
    {
      return;
    }

    if (!methodSymbol.IsStatic)
    {
      string methodName = $"{memberAccessExpressionSyntax.Expression}.{memberAccessExpressionSyntax.Name}";
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InstanceMethodNotSupportedDiagnosticDescriptor,
        location,
        methodName));
    }
    else if (methodSymbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
    {
      string methodName = $"{memberAccessExpressionSyntax.Expression}.{memberAccessExpressionSyntax.Name}";
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.PrivateMethodNotAccessibleDiagnosticDescriptor,
        location,
        methodName));
    }
  }

  private static List<string> DetectClosures(
    LambdaExpressionSyntax lambdaExpressionSyntax,
    SemanticModel semanticModel)
  {
    List<string> capturedVariables = [];

    if (lambdaExpressionSyntax.Body is null)
      return capturedVariables;

    foreach (IdentifierNameSyntax identifierNameSyntax in lambdaExpressionSyntax.Body.DescendantNodesAndSelf()
      .OfType<IdentifierNameSyntax>())
    {
      string name = identifierNameSyntax.Identifier.Text;

      if (identifierNameSyntax.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax && memberAccessExpressionSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is MemberBindingExpressionSyntax memberBindingExpressionSyntax && memberBindingExpressionSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is NameColonSyntax nameColonSyntax && nameColonSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is NameEqualsSyntax nameEqualsSyntax && nameEqualsSyntax.Name == identifierNameSyntax)
        continue;

      if (IsObjectInitializerTarget(identifierNameSyntax))
        continue;

      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifierNameSyntax);
      ISymbol? symbol = symbolInfo.Symbol;

      if (symbol is null)
      {
        capturedVariables.Add(name);
        continue;
      }

      switch (symbol)
      {
        case ILocalSymbol or IParameterSymbol:
          if (!IsDeclaredWithin(symbol, lambdaExpressionSyntax))
          {
            capturedVariables.Add(name);
          }

          break;

        case IFieldSymbol fieldSymbol when !fieldSymbol.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IPropertySymbol propertySymbol when !propertySymbol.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IMethodSymbol:
        case IFieldSymbol { IsStatic: true }:
        case IPropertySymbol { IsStatic: true }:
        case INamedTypeSymbol:
        case INamespaceSymbol:
          break;
      }
    }

    return capturedVariables;
  }

  private static List<string> DetectAnonymousMethodClosures(
    AnonymousMethodExpressionSyntax anonymousMethodExpressionSyntax,
    SemanticModel semanticModel)
  {
    List<string> capturedVariables = [];

    if (anonymousMethodExpressionSyntax.Block is null)
      return capturedVariables;

    foreach (IdentifierNameSyntax identifierNameSyntax in anonymousMethodExpressionSyntax.Block.DescendantNodes()
      .OfType<IdentifierNameSyntax>())
    {
      string name = identifierNameSyntax.Identifier.Text;

      if (identifierNameSyntax.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax && memberAccessExpressionSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is MemberBindingExpressionSyntax memberBindingExpressionSyntax && memberBindingExpressionSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is NameColonSyntax nameColonSyntax && nameColonSyntax.Name == identifierNameSyntax)
        continue;

      if (identifierNameSyntax.Parent is NameEqualsSyntax nameEqualsSyntax && nameEqualsSyntax.Name == identifierNameSyntax)
        continue;

      if (IsObjectInitializerTarget(identifierNameSyntax))
        continue;

      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifierNameSyntax);
      ISymbol? symbol = symbolInfo.Symbol;

      if (symbol is null)
      {
        capturedVariables.Add(name);
        continue;
      }

      switch (symbol)
      {
        case ILocalSymbol or IParameterSymbol:
          if (!IsDeclaredWithin(symbol, anonymousMethodExpressionSyntax))
          {
            capturedVariables.Add(name);
          }

          break;

        case IFieldSymbol fieldSymbol when !fieldSymbol.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IPropertySymbol propertySymbol when !propertySymbol.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IMethodSymbol:
        case IFieldSymbol { IsStatic: true }:
        case IPropertySymbol { IsStatic: true }:
        case INamedTypeSymbol:
        case INamespaceSymbol:
          break;
      }
    }

    return capturedVariables;
  }

  private static bool IsObjectInitializerTarget(IdentifierNameSyntax identifierNameSyntax)
  {
    if (identifierNameSyntax.Parent is not AssignmentExpressionSyntax assignmentExpressionSyntax)
      return false;

    if (assignmentExpressionSyntax.Left != identifierNameSyntax)
      return false;

    Microsoft.CodeAnalysis.SyntaxNode? currentSyntaxNode = assignmentExpressionSyntax.Parent;
    while (currentSyntaxNode is not null)
    {
      if (currentSyntaxNode is InitializerExpressionSyntax initializerExpressionSyntax &&
          initializerExpressionSyntax.Kind() == SyntaxKind.ObjectInitializerExpression)
      {
        return true;
      }

      if (currentSyntaxNode is StatementSyntax or MemberDeclarationSyntax)
        break;

      currentSyntaxNode = currentSyntaxNode.Parent;
    }

    return false;
  }

  private static bool IsDeclaredWithin(ISymbol symbol, Microsoft.CodeAnalysis.SyntaxNode handlerSyntaxNode)
  {
    foreach (SyntaxReference syntaxReference in symbol.DeclaringSyntaxReferences)
    {
      if (syntaxReference.SyntaxTree == handlerSyntaxNode.SyntaxTree && handlerSyntaxNode.Span.Contains(syntaxReference.Span))
        return true;
    }

    return false;
  }
}
