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

  public static bool IsPotentialMatch(RoslynSyntaxNode node)
  {
    if (node is not InvocationExpressionSyntax invocation)
      return false;

    SimpleNameSyntax? name = invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => memberAccess.Name,
      MemberBindingExpressionSyntax memberBinding => memberBinding.Name,
      _ => null
    };

    return name?.Identifier.ValueText == MethodName;
  }

  public static bool TryGetMemberCall(InvocationExpressionSyntax invocation, out SimpleNameSyntax name, out ExpressionSyntax receiver)
  {
    switch (invocation.Expression)
    {
      case MemberAccessExpressionSyntax memberAccess:
        name = memberAccess.Name;
        receiver = memberAccess.Expression;
        return true;

      case MemberBindingExpressionSyntax memberBinding when FindConditionalAccess(invocation) is { } conditionalAccess:
        name = memberBinding.Name;
        receiver = conditionalAccess.Expression;
        return true;

      default:
        name = null!;
        receiver = null!;
        return false;
    }
  }

  public static RoslynSyntaxNode EntryPointScope(RoslynSyntaxNode node)
  {
    MemberDeclarationSyntax? member = node.FirstAncestorOrSelf<MemberDeclarationSyntax>();
    return member is null or GlobalStatementSyntax ? node.SyntaxTree.GetRoot() : member;
  }

  private static ConditionalAccessExpressionSyntax? FindConditionalAccess(InvocationExpressionSyntax invocation)
  {
    for (RoslynSyntaxNode node = invocation; node.Parent is not null; node = node.Parent)
    {
      if (node.Parent is ConditionalAccessExpressionSyntax conditionalAccess && conditionalAccess.WhenNotNull == node)
        return conditionalAccess;
    }

    return null;
  }

  public static InterceptSiteModel? Extract
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax invocation)
      return null;

    if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
      return null;

    SymbolInfo symbolInfo = context.SemanticModel.GetSymbolInfo(invocation, cancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return null;

    INamedTypeSymbol? containingType = methodSymbol.ContainingType;
    if (containingType?.Name != "NuruApp")
      return null;

    return InterceptSiteExtractor.Extract(context.SemanticModel, invocation);
  }

  public static RunAsyncCall? LocateCall
  (
    GeneratorSyntaxContext context,
    CancellationToken cancellationToken
  )
  {
    if (context.Node is not InvocationExpressionSyntax invocation)
      return null;

    if (!TryGetMemberCall(invocation, out SimpleNameSyntax name, out ExpressionSyntax receiver))
      return null;

    if (context.SemanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol { ContainingType.Name: "NuruApp" })
      return null;

    return new RunAsyncCall(
      InterceptSiteExtractor.Extract(context.SemanticModel, invocation),
      name.GetLocation(),
      EntryPointScope(invocation).GetLocation(),
      DescribeReceiver(receiver));
  }

  private static string DescribeReceiver(ExpressionSyntax receiver)
  {
    const int MaxLength = 60;
    string text = string.Join(" ", receiver.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    return text.Length <= MaxLength ? text : text[..(MaxLength - 3)] + "...";
  }
}

internal sealed record RunAsyncCall(InterceptSiteModel? Site, Location Location, Location Scope, string ReceiverText);
