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
// - A reduced extension call with explicit type arguments is left as written: the static form would need all
//   of them.
// - A right-hand side of a member access, an alias-qualified name, and argument or initializer labels resolve
//   through their left side, so they are not qualified.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class LambdaBodyQualifier
{
  public static string Qualify(RoslynSyntaxNode body, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(body);
    ArgumentNullException.ThrowIfNull(semanticModel);

    if (body.SyntaxTree != semanticModel.SyntaxTree)
    {
      if (!semanticModel.Compilation.ContainsSyntaxTree(body.SyntaxTree))
        return body.ToFullString();

      semanticModel = semanticModel.Compilation.GetSemanticModel(body.SyntaxTree);
    }

    Dictionary<RoslynSyntaxNode, Func<RoslynSyntaxNode, RoslynSyntaxNode?>> replacements = [];

    foreach (RoslynSyntaxNode node in body.DescendantNodesAndSelf())
    {
      cancellationToken.ThrowIfCancellationRequested();

      switch (node)
      {
        case SimpleNameSyntax name:
          string? prefix = GetQualifyingPrefix(name, semanticModel, cancellationToken, out bool replaceWhole);
          if (prefix is not null)
            replacements[name] = rewritten => QualifyName((SimpleNameSyntax)rewritten, prefix, replaceWhole);
          break;

        case InvocationExpressionSyntax invocation:
          string? extensionType = GetExtensionContainingType(invocation, semanticModel, cancellationToken);
          if (extensionType is not null)
            replacements[invocation] = rewritten => ToStaticExtensionCall((InvocationExpressionSyntax)rewritten, extensionType);
          break;
      }
    }

    if (replacements.Count == 0)
      return body.ToFullString();

    WrapQualifiedInterpolations(body, replacements);

    RoslynSyntaxNode result = body.ReplaceNodes(
      replacements.Keys,
      (original, rewritten) => replacements[original](rewritten) ?? rewritten);

    return result.ToFullString();
  }

  private static void WrapQualifiedInterpolations(RoslynSyntaxNode body, Dictionary<RoslynSyntaxNode, Func<RoslynSyntaxNode, RoslynSyntaxNode?>> replacements)
  {
    InterpolationSyntax[] holes =
    [
      .. body.DescendantNodes()
        .OfType<InterpolationSyntax>()
        .Where(hole => hole.Expression is not ParenthesizedExpressionSyntax
          && hole.Expression.DescendantNodesAndSelf().Any(replacements.ContainsKey))
    ];

    foreach (InterpolationSyntax hole in holes)
    {
      replacements[hole] = rewritten =>
      {
        InterpolationSyntax interpolation = (InterpolationSyntax)rewritten;
        return interpolation.WithExpression(
          SyntaxFactory.ParenthesizedExpression(interpolation.Expression.WithoutTrivia())
            .WithTriviaFrom(interpolation.Expression));
      };
    }
  }

  private static string? GetQualifyingPrefix(SimpleNameSyntax name, SemanticModel semanticModel, CancellationToken cancellationToken, out bool replaceWhole)
  {
    replaceWhole = false;

    if (!IsUnqualifiedPosition(name))
      return null;

    if (name is IdentifierNameSyntax { IsVar: true })
      return null;

    ISymbol? symbol = GetSymbol(name, semanticModel, cancellationToken);

    switch (symbol)
    {
      case INamespaceSymbol ns when !ns.IsGlobalNamespace:
        replaceWhole = true;
        return ns.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      case INamedTypeSymbol type when type.TypeKind is not TypeKind.Error and not TypeKind.Dynamic:
        if (name is GenericNameSyntax)
          return GetContainerText(type);

        replaceWhole = true;
        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      case IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol
        when symbol.IsStatic && symbol.ContainingSymbol is INamedTypeSymbol containingType && IsMember(symbol):
        return containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

      default:
        return null;
    }
  }

  private static bool IsUnqualifiedPosition(SimpleNameSyntax name) =>
    name.Parent switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Expression == name,
      QualifiedNameSyntax qualified => qualified.Left == name,
      MemberBindingExpressionSyntax => false,
      AliasQualifiedNameSyntax => false,
      NameColonSyntax => false,
      NameEqualsSyntax => false,
      AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
      _ => true
    };

  private static ISymbol? GetSymbol(RoslynSyntaxNode node, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    SymbolInfo info = semanticModel.GetSymbolInfo(node, cancellationToken);
    if (info.Symbol is not null)
      return info.Symbol;

    ImmutableArray<ISymbol> candidates = info.CandidateSymbols;
    if (candidates.IsEmpty)
      return null;

    ISymbol first = candidates[0];
    return candidates.All(c => c.Kind == first.Kind
        && c.IsStatic == first.IsStatic
        && SymbolEqualityComparer.Default.Equals(c.ContainingSymbol, first.ContainingSymbol))
      ? first
      : null;
  }

  private static bool IsMember(ISymbol symbol) =>
    symbol is not IMethodSymbol method || method.MethodKind == MethodKind.Ordinary;

  private static string GetContainerText(INamedTypeSymbol type)
  {
    if (type.ContainingType is not null)
      return type.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    return type.ContainingNamespace is null or { IsGlobalNamespace: true }
      ? "global::"
      : type.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static TypeSyntax QualifyName(SimpleNameSyntax rewritten, string prefix, bool replaceWhole)
  {
    string separator = prefix.EndsWith("::", StringComparison.Ordinal) ? "" : ".";
    string text = replaceWhole
      ? prefix
      : prefix + separator + rewritten.WithoutTrivia().ToFullString();

    return SyntaxFactory.ParseTypeName(text).WithTriviaFrom(rewritten);
  }

  private static string? GetExtensionContainingType(InvocationExpressionSyntax invocation, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    if (invocation.Expression is not MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } memberAccess)
      return null;

    if (GetSymbol(invocation, semanticModel, cancellationToken) is not IMethodSymbol { MethodKind: MethodKind.ReducedExtension } method)
      return null;

    IMethodSymbol? reducedFrom = method.ReducedFrom;
    if (reducedFrom?.Parameters.IsEmpty != false || reducedFrom.Parameters[0].RefKind != RefKind.None)
      return null;

    if (memberAccess.Name is GenericNameSyntax && reducedFrom.TypeParameters.Length != method.TypeParameters.Length)
      return null;

    return method.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
  }

  private static ExpressionSyntax? ToStaticExtensionCall(InvocationExpressionSyntax rewritten, string containingType)
  {
    if (rewritten.Expression is not MemberAccessExpressionSyntax memberAccess)
      return null;

    string receiver = memberAccess.Expression.WithoutTrivia().ToFullString();
    SeparatedSyntaxList<ArgumentSyntax> arguments = rewritten.ArgumentList.Arguments;
    string rest = arguments.Count == 0 ? "" : ", " + arguments.ToFullString();

    string text = $"{containingType}.{memberAccess.Name.WithoutTrivia().ToFullString()}({receiver}{rest})";

    return SyntaxFactory.ParseExpression(text).WithTriviaFrom(rewritten);
  }
}
