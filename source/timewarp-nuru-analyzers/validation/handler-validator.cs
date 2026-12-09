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
    ExpressionSyntax handlerExpression,
    SemanticModel semanticModel,
    Location location)
  {
    List<Diagnostic> diagnostics = [];

    switch (handlerExpression)
    {
      case ParenthesizedLambdaExpressionSyntax lambda:
        ValidateLambdaHandler(lambda, semanticModel, location, diagnostics);
        break;

      case SimpleLambdaExpressionSyntax lambda:
        ValidateLambdaHandler(lambda, semanticModel, location, diagnostics);
        break;

      case AnonymousMethodExpressionSyntax anonymousMethod:
        ValidateAnonymousMethodHandler(anonymousMethod, semanticModel, location, diagnostics);
        break;

      case IdentifierNameSyntax identifier:
        ValidateMethodGroupHandler(identifier, semanticModel, location, diagnostics);
        break;

      case MemberAccessExpressionSyntax memberAccess:
        ValidateMemberAccessHandler(memberAccess, semanticModel, location, diagnostics);
        break;

      default:
        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.UnsupportedHandlerExpression,
          location,
          handlerExpression.Kind().ToString()));
        break;
    }

    return [.. diagnostics];
  }

  private static void ValidateAnonymousMethodHandler(
    AnonymousMethodExpressionSyntax anonymousMethod,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    if (anonymousMethod.ParameterList is not null)
    {
      foreach (Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax param in anonymousMethod.ParameterList.Parameters)
      {
        if (param.Identifier.Text == "_")
        {
          diagnostics.Add(Diagnostic.Create(
            DiagnosticDescriptors.DiscardParameterNotSupported,
            location));
          return;
        }
      }
    }

    List<string> capturedVariables = DetectAnonymousMethodClosures(anonymousMethod, semanticModel);

    if (capturedVariables.Count > 0)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ClosureNotAllowed,
        location,
        string.Join(", ", capturedVariables)));
    }
  }

  private static void ValidateLambdaHandler(
    LambdaExpressionSyntax lambda,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    if (HasDiscardParameters(lambda))
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.DiscardParameterNotSupported,
        location));
      return;
    }

    List<string> capturedVariables = DetectClosures(lambda, semanticModel);

    if (capturedVariables.Count > 0)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.ClosureNotAllowed,
        location,
        string.Join(", ", capturedVariables)));
    }
  }

  private static bool HasDiscardParameters(LambdaExpressionSyntax lambda)
  {
    switch (lambda)
    {
      case SimpleLambdaExpressionSyntax simple:
        return simple.Parameter.Identifier.Text == "_";

      case ParenthesizedLambdaExpressionSyntax parenthesized:
        foreach (Microsoft.CodeAnalysis.CSharp.Syntax.ParameterSyntax param in parenthesized.ParameterList.Parameters)
        {
          if (param.Identifier.Text == "_")
            return true;
        }

        return false;

      default:
        return false;
    }
  }

  private static void ValidateMethodGroupHandler(
    IdentifierNameSyntax identifier,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifier);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
    {
      return;
    }

    if (!methodSymbol.IsStatic)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InstanceMethodNotSupported,
        location,
        methodSymbol.Name));
    }
    else if (methodSymbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.PrivateMethodNotAccessible,
        location,
        methodSymbol.Name));
    }
  }

  private static void ValidateMemberAccessHandler(
    MemberAccessExpressionSyntax memberAccess,
    SemanticModel semanticModel,
    Location location,
    List<Diagnostic> diagnostics)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(memberAccess);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
    {
      return;
    }

    if (!methodSymbol.IsStatic)
    {
      string methodName = $"{memberAccess.Expression}.{memberAccess.Name}";
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InstanceMethodNotSupported,
        location,
        methodName));
    }
    else if (methodSymbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected)
    {
      string methodName = $"{memberAccess.Expression}.{memberAccess.Name}";
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.PrivateMethodNotAccessible,
        location,
        methodName));
    }
  }

  private static List<string> DetectClosures(
    LambdaExpressionSyntax lambda,
    SemanticModel semanticModel)
  {
    List<string> capturedVariables = [];

    if (lambda.Body is null)
      return capturedVariables;

    foreach (IdentifierNameSyntax identifier in lambda.Body.DescendantNodesAndSelf()
      .OfType<IdentifierNameSyntax>())
    {
      string name = identifier.Identifier.Text;

      if (identifier.Parent is MemberAccessExpressionSyntax ma && ma.Name == identifier)
        continue;

      if (identifier.Parent is MemberBindingExpressionSyntax mb && mb.Name == identifier)
        continue;

      if (identifier.Parent is NameColonSyntax nc && nc.Name == identifier)
        continue;

      if (identifier.Parent is NameEqualsSyntax ne && ne.Name == identifier)
        continue;

      if (IsObjectInitializerTarget(identifier))
        continue;

      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifier);
      ISymbol? symbol = symbolInfo.Symbol;

      if (symbol is null)
      {
        capturedVariables.Add(name);
        continue;
      }

      switch (symbol)
      {
        case ILocalSymbol or IParameterSymbol:
          if (!IsDeclaredWithin(symbol, lambda))
          {
            capturedVariables.Add(name);
          }

          break;

        case IFieldSymbol field when !field.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IPropertySymbol prop when !prop.IsStatic:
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
    AnonymousMethodExpressionSyntax anonymousMethod,
    SemanticModel semanticModel)
  {
    List<string> capturedVariables = [];

    if (anonymousMethod.Block is null)
      return capturedVariables;

    foreach (IdentifierNameSyntax identifier in anonymousMethod.Block.DescendantNodes()
      .OfType<IdentifierNameSyntax>())
    {
      string name = identifier.Identifier.Text;

      if (identifier.Parent is MemberAccessExpressionSyntax ma && ma.Name == identifier)
        continue;

      if (identifier.Parent is MemberBindingExpressionSyntax mb && mb.Name == identifier)
        continue;

      if (identifier.Parent is NameColonSyntax nc && nc.Name == identifier)
        continue;

      if (identifier.Parent is NameEqualsSyntax ne && ne.Name == identifier)
        continue;

      if (IsObjectInitializerTarget(identifier))
        continue;

      SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(identifier);
      ISymbol? symbol = symbolInfo.Symbol;

      if (symbol is null)
      {
        capturedVariables.Add(name);
        continue;
      }

      switch (symbol)
      {
        case ILocalSymbol or IParameterSymbol:
          if (!IsDeclaredWithin(symbol, anonymousMethod))
          {
            capturedVariables.Add(name);
          }

          break;

        case IFieldSymbol field when !field.IsStatic:
          capturedVariables.Add($"this.{name}");
          break;

        case IPropertySymbol prop when !prop.IsStatic:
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

  private static bool IsObjectInitializerTarget(IdentifierNameSyntax identifier)
  {
    if (identifier.Parent is not AssignmentExpressionSyntax assignment)
      return false;

    if (assignment.Left != identifier)
      return false;

    Microsoft.CodeAnalysis.SyntaxNode? current = assignment.Parent;
    while (current is not null)
    {
      if (current is InitializerExpressionSyntax initializer &&
          initializer.Kind() == SyntaxKind.ObjectInitializerExpression)
      {
        return true;
      }

      if (current is StatementSyntax or MemberDeclarationSyntax)
        break;

      current = current.Parent;
    }

    return false;
  }

  private static bool IsDeclaredWithin(ISymbol symbol, Microsoft.CodeAnalysis.SyntaxNode handler)
  {
    foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
    {
      if (reference.SyntaxTree == handler.SyntaxTree && handler.Span.Contains(reference.Span))
        return true;
    }

    return false;
  }
}
