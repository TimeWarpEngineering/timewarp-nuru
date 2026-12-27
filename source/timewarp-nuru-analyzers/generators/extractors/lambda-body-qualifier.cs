#region Purpose
// Produces the source text of a delegate handler's body with every name that resolved through the
// caller's scope written fully qualified, so the body still compiles once the generator inlines it
// into TimeWarp.Nuru.Generated.
#endregion

#region Design
// The generator inlines a lambda body as a local function inside GeneratedInterceptor, which lives in
// TimeWarp.Nuru.Generated. The caller's namespace, usings inside its namespace block, and its
// enclosing class are not in scope there. Copying the body as syntax text therefore failed CS0103,
// CS0246, or CS1061 whenever the body named such a type or member.
//
// The semantic model decides what each name means at the original site:
// - a name that binds to a type or namespace becomes its global:: form;
// - an unqualified static member (enclosing class or `using static`) gets its containing type;
// - a reduced extension call `x.M(a)` becomes the static call `global::N.T.M(x, a)`.
// Locals, parameters, instance members, type parameters, and the right side of a member access
// stay as written. Text is never parsed for meaning; only the replacement name is built as text.
//
// Members the generated class cannot access (a private member of the enclosing class) still fail;
// qualifying cannot change accessibility.
// - Binding uses the body's own syntax tree when it can: the interpreter may follow a builder into another
//   file, and a lowered or decompiled body may come from a tree outside the compilation.
// - An interpolation hole that gains a qualified name is parenthesized, because a top-level colon inside a
//   hole starts the format string and `{global::N.T.M()}` would not parse.
// - `var` is kept as written: it binds to the inferred type, which may be unnameable (anonymous type).
// - Replacement names use ParseTypeName, not ParseName, because an alias can name a tuple, array or keyword
//   type.
// - Two referenced assemblies can expose the same extension class name (LoggingBuilderExtensions).
//   Keep extension syntax when a static call would be ambiguous, and qualify its arguments as usual.
// - A reduced extension call with explicit type arguments is left as written: the static form would need all
//   of them.
// - A right-hand side of a member access, an alias-qualified name, and argument or initializer labels resolve
//   through their left side, so they are not qualified.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class LambdaBodyQualifier
{
  public static string Qualify(RoslynSyntaxNode bodySyntaxNode, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(bodySyntaxNode);
    ArgumentNullException.ThrowIfNull(semanticModel);

    if (bodySyntaxNode.SyntaxTree != semanticModel.SyntaxTree)
    {
      if (!semanticModel.Compilation.ContainsSyntaxTree(bodySyntaxNode.SyntaxTree))
        return bodySyntaxNode.ToFullString();

      semanticModel = semanticModel.ForNode(bodySyntaxNode);
    }

    Dictionary<RoslynSyntaxNode, Func<RoslynSyntaxNode, RoslynSyntaxNode?>> replacements = [];

    foreach (RoslynSyntaxNode syntaxNode in bodySyntaxNode.DescendantNodesAndSelf())
    {
      cancellationToken.ThrowIfCancellationRequested();

      switch (syntaxNode)
      {
        case SimpleNameSyntax simpleNameSyntax:
          string? prefix = GetQualifyingPrefix(simpleNameSyntax, semanticModel, cancellationToken, out bool replaceWhole);
          if (prefix is not null)
            replacements[simpleNameSyntax] = eachSyntaxNode => QualifyName((SimpleNameSyntax)eachSyntaxNode, prefix, replaceWhole);
          break;

        case InvocationExpressionSyntax invocationExpressionSyntax:
          string? extensionType = GetExtensionContainingType(invocationExpressionSyntax, semanticModel, cancellationToken);
          if (extensionType is not null)
            replacements[invocationExpressionSyntax] = eachSyntaxNode => ToStaticExtensionCall((InvocationExpressionSyntax)eachSyntaxNode, extensionType);
          break;
      }
    }

    if (replacements.Count == 0)
      return bodySyntaxNode.ToFullString();

    WrapQualifiedInterpolations(bodySyntaxNode, replacements);

    RoslynSyntaxNode resultSyntaxNode = bodySyntaxNode.ReplaceNodes(
      replacements.Keys,
      (eachSyntaxNode, itemSyntaxNode) => replacements[eachSyntaxNode](itemSyntaxNode) ?? itemSyntaxNode);

    return resultSyntaxNode.ToFullString();
  }

  private static void WrapQualifiedInterpolations(RoslynSyntaxNode bodySyntaxNode, Dictionary<RoslynSyntaxNode, Func<RoslynSyntaxNode, RoslynSyntaxNode?>> replacements)
  {
    InterpolationSyntax[] holes =
    [
      .. bodySyntaxNode.DescendantNodes()
        .OfType<InterpolationSyntax>()
        .Where(interpolationSyntax => interpolationSyntax.Expression is not ParenthesizedExpressionSyntax
          && interpolationSyntax.Expression.DescendantNodesAndSelf().Any(replacements.ContainsKey))
    ];

    foreach (InterpolationSyntax holeInterpolationSyntax in holes)
    {
      replacements[holeInterpolationSyntax] = syntaxNode =>
      {
        InterpolationSyntax interpolationSyntax = (InterpolationSyntax)syntaxNode;
        return interpolationSyntax.WithExpression(
          SyntaxFactory.ParenthesizedExpression(interpolationSyntax.Expression.WithoutTrivia())
            .WithTriviaFrom(interpolationSyntax.Expression));
      };
    }
  }

  private static string? GetQualifyingPrefix(SimpleNameSyntax simpleNameSyntax, SemanticModel semanticModel, CancellationToken cancellationToken, out bool replaceWhole)
  {
    replaceWhole = false;

    if (!IsUnqualifiedPosition(simpleNameSyntax))
      return null;

    if (simpleNameSyntax is IdentifierNameSyntax { IsVar: true })
      return null;

    ISymbol? symbol = GetSymbol(simpleNameSyntax, semanticModel, cancellationToken);

    switch (symbol)
    {
      case INamespaceSymbol namespaceSymbol when !namespaceSymbol.IsGlobalNamespace:
        replaceWhole = true;
        return namespaceSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      case INamedTypeSymbol namedTypeSymbol when namedTypeSymbol.TypeKind is not TypeKind.Error and not TypeKind.Dynamic:
        if (simpleNameSyntax is GenericNameSyntax)
          return GetContainerText(namedTypeSymbol);

        replaceWhole = true;
        return namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      case IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol
        when symbol.IsStatic && symbol.ContainingSymbol is INamedTypeSymbol containingNamedTypeSymbol && IsMember(symbol):
        return containingNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      default:
        return null;
    }
  }

  private static bool IsUnqualifiedPosition(SimpleNameSyntax simpleNameSyntax) =>
    simpleNameSyntax.Parent switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Expression == simpleNameSyntax,
      QualifiedNameSyntax qualifiedNameSyntax => qualifiedNameSyntax.Left == simpleNameSyntax,
      MemberBindingExpressionSyntax => false,
      AliasQualifiedNameSyntax => false,
      NameColonSyntax => false,
      NameEqualsSyntax => false,
      AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignmentExpressionSyntax => assignmentExpressionSyntax.Left != simpleNameSyntax,
      _ => true
    };

  private static ISymbol? GetSymbol(RoslynSyntaxNode syntaxNode, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(syntaxNode, cancellationToken);
    if (symbolInfo.Symbol is not null)
      return symbolInfo.Symbol;

    ImmutableArray<ISymbol> candidates = symbolInfo.CandidateSymbols;
    if (candidates.IsEmpty)
      return null;

    ISymbol firstSymbol = candidates[0];
    return candidates.All(symbol => symbol.Kind == firstSymbol.Kind
        && symbol.IsStatic == firstSymbol.IsStatic
        && SymbolEqualityComparer.Default.Equals(symbol.ContainingSymbol, firstSymbol.ContainingSymbol))
      ? firstSymbol
      : null;
  }

  private static bool IsMember(ISymbol symbol) =>
    symbol is not IMethodSymbol methodSymbol || methodSymbol.MethodKind == MethodKind.Ordinary;

  private static string GetContainerText(INamedTypeSymbol namedTypeSymbol)
  {
    if (namedTypeSymbol.ContainingType is not null)
      return namedTypeSymbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    return namedTypeSymbol.ContainingNamespace is null or { IsGlobalNamespace: true }
      ? "global::"
      : namedTypeSymbol.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static TypeSyntax QualifyName(SimpleNameSyntax rewrittenSimpleNameSyntax, string prefix, bool replaceWhole)
  {
    string separator = prefix.EndsWith("::", StringComparison.Ordinal) ? "" : ".";
    string text = replaceWhole
      ? prefix
      : prefix + separator + rewrittenSimpleNameSyntax.WithoutTrivia().ToFullString();

    return SyntaxFactory.ParseTypeName(text).WithTriviaFrom(rewrittenSimpleNameSyntax);
  }

  private static string? GetExtensionContainingType(InvocationExpressionSyntax invocationExpressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } memberAccessExpressionSyntax)
      return null;

    if (GetSymbol(invocationExpressionSyntax, semanticModel, cancellationToken) is not IMethodSymbol { MethodKind: MethodKind.ReducedExtension } methodSymbol)
      return null;

    IMethodSymbol? reducedFromMethodSymbol = methodSymbol.ReducedFrom;
    if (reducedFromMethodSymbol?.Parameters.IsEmpty != false || reducedFromMethodSymbol.Parameters[0].RefKind != RefKind.None)
      return null;

    if (memberAccessExpressionSyntax.Name is GenericNameSyntax && reducedFromMethodSymbol.TypeParameters.Length != methodSymbol.TypeParameters.Length)
      return null;

    INamedTypeSymbol containerNamedTypeSymbol = methodSymbol.ContainingType;
    if (!SymbolEqualityComparer.Default.Equals(
          semanticModel.Compilation.GetTypeByMetadataName(containerNamedTypeSymbol.ToDisplayString()),
          containerNamedTypeSymbol))
    {
      return null;
    }

    return containerNamedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static ExpressionSyntax? ToStaticExtensionCall(InvocationExpressionSyntax rewrittenInvocationExpressionSyntax, string containingType)
  {
    if (rewrittenInvocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    string receiver = memberAccessExpressionSyntax.Expression.WithoutTrivia().ToFullString();
    SeparatedSyntaxList<ArgumentSyntax> argumentsSeparatedSyntaxList = rewrittenInvocationExpressionSyntax.ArgumentList.Arguments;
    string rest = argumentsSeparatedSyntaxList.Count == 0 ? "" : ", " + argumentsSeparatedSyntaxList.ToFullString();

    string text = $"{containingType}.{memberAccessExpressionSyntax.Name.WithoutTrivia().ToFullString()}({receiver}{rest})";

    return SyntaxFactory.ParseExpression(text).WithTriviaFrom(rewrittenInvocationExpressionSyntax);
  }
}
