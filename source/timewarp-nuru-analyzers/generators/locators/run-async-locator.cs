#region Purpose
// Locator for app.RunAsync(...) call sites.
// This is the entry point for the V2 generator - we intercept this method.
#endregion

#region Design
// - The syntactic filter accepts both `app.RunAsync(...)` and `app?.RunAsync(...)`.
// - TryGetMemberCall resolves `x?.M(...)` by finding the conditional access whose WhenNotNull holds the call.
// - EntryPointScope is what NURU_I001 suppression compares: the enclosing member, or the compilation unit for
//   top-level statements and nodes outside any member.
// - Extract relies on the InterceptableLocation Roslyn API; a call it cannot intercept yields a null site.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

internal static class RunAsyncLocator
{
  private const string MethodName = "RunAsync";

  public static bool IsPotentialMatch(RoslynSyntaxNode syntaxNode)
  {
    if (syntaxNode is not InvocationExpressionSyntax invocationExpressionSyntax)
      return false;

    SimpleNameSyntax? simpleNameSyntax = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => memberAccessExpressionSyntax.Name,
      MemberBindingExpressionSyntax memberBindingExpressionSyntax => memberBindingExpressionSyntax.Name,
      _ => null
    };

    return simpleNameSyntax?.Identifier.ValueText == MethodName;
  }

  public static bool TryGetMemberCall(InvocationExpressionSyntax invocationExpressionSyntax, out SimpleNameSyntax simpleNameSyntax, out ExpressionSyntax receiverExpressionSyntax)
  {
    switch (invocationExpressionSyntax.Expression)
    {
      case MemberAccessExpressionSyntax memberAccessExpressionSyntax:
        simpleNameSyntax = memberAccessExpressionSyntax.Name;
        receiverExpressionSyntax = memberAccessExpressionSyntax.Expression;
        return true;

      case MemberBindingExpressionSyntax memberBindingExpressionSyntax when FindConditionalAccess(invocationExpressionSyntax) is { } conditionalAccessExpressionSyntax:
        simpleNameSyntax = memberBindingExpressionSyntax.Name;
        receiverExpressionSyntax = conditionalAccessExpressionSyntax.Expression;
        return true;

      default:
        simpleNameSyntax = null!;
        receiverExpressionSyntax = null!;
        return false;
    }
  }

  public static RoslynSyntaxNode EntryPointScope(RoslynSyntaxNode syntaxNode)
  {
    MemberDeclarationSyntax? memberDeclarationSyntax = syntaxNode.FirstAncestorOrSelf<MemberDeclarationSyntax>();
    return memberDeclarationSyntax is null or GlobalStatementSyntax ? syntaxNode.SyntaxTree.GetRoot() : memberDeclarationSyntax;
  }

  private static ConditionalAccessExpressionSyntax? FindConditionalAccess(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    for (RoslynSyntaxNode syntaxNode = invocationExpressionSyntax; syntaxNode.Parent is not null; syntaxNode = syntaxNode.Parent)
    {
      if (syntaxNode.Parent is ConditionalAccessExpressionSyntax conditionalAccessExpressionSyntax && conditionalAccessExpressionSyntax.WhenNotNull == syntaxNode)
        return conditionalAccessExpressionSyntax;
    }

    return null;
  }

  public static InterceptSiteModel? Extract
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
      return null;

    SymbolInfo symbolInfo = generatorSyntaxContext.SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return null;

    INamedTypeSymbol? containingNamedTypeSymbol = methodSymbol.ContainingType;
    if (containingNamedTypeSymbol?.Name != "NuruApp")
      return null;

    return InterceptSiteExtractor.Extract(generatorSyntaxContext.SemanticModel, invocationExpressionSyntax);
  }

  public static RunAsyncCall? LocateCall
  (
    GeneratorSyntaxContext generatorSyntaxContext,
    CancellationToken cancellationToken
  )
  {
    if (generatorSyntaxContext.Node is not InvocationExpressionSyntax invocationExpressionSyntax)
      return null;

    if (!TryGetMemberCall(invocationExpressionSyntax, out SimpleNameSyntax simpleNameSyntax, out ExpressionSyntax receiverExpressionSyntax))
      return null;

    if (generatorSyntaxContext.SemanticModel.GetSymbolInfo(invocationExpressionSyntax, cancellationToken).Symbol is not IMethodSymbol { ContainingType.Name: "NuruApp" })
      return null;

    return new RunAsyncCall(
      InterceptSiteExtractor.Extract(generatorSyntaxContext.SemanticModel, invocationExpressionSyntax),
      simpleNameSyntax.GetLocation(),
      EntryPointScope(invocationExpressionSyntax).GetLocation(),
      DescribeReceiver(receiverExpressionSyntax),
      IsDiscardedAtTopLevel(invocationExpressionSyntax, generatorSyntaxContext.SemanticModel, cancellationToken));
  }

  private static bool IsDiscardedAtTopLevel(InvocationExpressionSyntax invocationExpressionSyntax, SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    RoslynSyntaxNode syntaxNode = invocationExpressionSyntax;
    while (syntaxNode.Parent is ParenthesizedExpressionSyntax or AwaitExpressionSyntax or ConditionalAccessExpressionSyntax
      || syntaxNode.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ConfigureAwait", Parent: InvocationExpressionSyntax })
    {
      syntaxNode = syntaxNode.Parent is MemberAccessExpressionSyntax ? syntaxNode.Parent.Parent! : syntaxNode.Parent;
    }

    if (syntaxNode.Parent is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "_" } identifierNameSyntax } assignmentExpressionSyntax
      && semanticModel.GetSymbolInfo(identifierNameSyntax, cancellationToken).Symbol is IDiscardSymbol)
    {
      syntaxNode = assignmentExpressionSyntax;
    }

    if (syntaxNode.Parent is not ExpressionStatementSyntax)
      return false;

    foreach (RoslynSyntaxNode ancestorSyntaxNode in syntaxNode.Ancestors())
    {
      if (ancestorSyntaxNode is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
        return false;
      if (ancestorSyntaxNode is GlobalStatementSyntax)
        return true;
    }

    return false;
  }

  private static string DescribeReceiver(ExpressionSyntax receiverExpressionSyntax)
  {
    const int MaxLength = 60;
    string text = string.Join(" ", receiverExpressionSyntax.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    return text.Length <= MaxLength ? text : text[..(MaxLength - 3)] + "...";
  }
}

internal sealed record RunAsyncCall(InterceptSiteModel? InterceptSiteModel, Location Location, Location ScopeLocation, string ReceiverText, bool IsDiscardedAtTopLevel);
