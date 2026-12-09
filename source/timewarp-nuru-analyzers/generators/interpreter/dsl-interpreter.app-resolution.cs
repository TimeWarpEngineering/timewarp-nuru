#region Purpose
// Built-app lookup and variable assignment tracking for the DSL interpreter.
#endregion

#region Design
// - Entry point calls (RunAsync, RunReplAsync) are found by method symbol wherever they sit in an expression
//   because the statement walk only reaches the shapes it evaluates; they are bound after the walk using the
//   state it produced, so no builder chain is evaluated twice.
// - A call the walk already bound is skipped, so one call site never lands on two apps.
// - A variable assigned more than one app resolves (AppAt) to the last assignment before the call in source
//   order.
// - Inside a lambda, anonymous method or local function, source position says nothing about what a captured
//   variable holds when it runs. Only an assignment inside the call's innermost closure counts as before the
//   call; otherwise the variable resolves only when every write gave it the same app.
// - A captured variable assigned two apps, or with a write the interpretation did not record (the walk does
//   not enter closures, and a Build() inside a closure is its own interpretation), is left for NURU_I001.
// - A `null` or `default` write (also in parentheses, with `!`, or cast) never holds an app and is ignored
//   when looking for unrecorded writes.
// - Only variables that hold an app at some point are tracked; a later non-app assignment is recorded as null
//   so a call after it is not bound.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class DslInterpreter
{
  private IrAppBuilder? FindBuiltApp(InvocationExpressionSyntax buildInvocation) =>
    BuildCalls.TryGetValue(buildInvocation, out IrAppBuilder? app) ? app : null;

  private static RoslynSyntaxNode EnclosingMember(RoslynSyntaxNode node) =>
    (RoslynSyntaxNode?)node.FirstAncestorOrSelf<MemberDeclarationSyntax>() ?? node;

  private void RegisterEntryPointCalls(RoslynSyntaxNode region)
  {
    foreach (InvocationExpressionSyntax invocation in region.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
    {
      CancellationToken.ThrowIfCancellationRequested();

      if (BoundEntryPointCalls.Contains(invocation))
        continue;

      if (!RunAsyncLocator.TryGetMemberCall(invocation, out SimpleNameSyntax name, out ExpressionSyntax receiver))
        continue;

      string methodName = name.Identifier.ValueText;
      if (methodName is not ("RunAsync" or "RunReplAsync"))
        continue;

      if (SemanticModel.GetSymbolInfo(invocation, CancellationToken).Symbol is not IMethodSymbol { ContainingType.Name: "NuruApp" })
        continue;

      if (ResolveBuiltApp(receiver, invocation) is not IrAppBuilder appBuilder)
        continue;

      InterceptSiteModel? site = InterceptSiteExtractor.Extract(SemanticModel, invocation);
      if (site is null)
        continue;

      appBuilder.AddInterceptSite(methodName, site);
      BoundEntryPointCalls.Add(invocation);
    }
  }

  private IrAppBuilder? ResolveBuiltApp(ExpressionSyntax receiver, InvocationExpressionSyntax call)
  {
    switch (receiver)
    {
      case ParenthesizedExpressionSyntax parenthesized:
        return ResolveBuiltApp(parenthesized.Expression, call);

      case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
        return ResolveBuiltApp(postfix.Operand, call);

      case InvocationExpressionSyntax invocation:
        return FindBuiltApp(invocation);

      case IdentifierNameSyntax or MemberAccessExpressionSyntax:
        ISymbol? symbol = SemanticModel.GetSymbolInfo(receiver, CancellationToken).Symbol;
        if (symbol is null)
          return null;

        if (AppAssignments.TryGetValue(symbol, out List<AppAssignment>? assignments))
          return AppAt(symbol, assignments, call);

        return VariableState.TryGetValue(symbol, out object? value) ? AsAppBuilder(value) : null;

      default:
        return null;
    }
  }

  private IrAppBuilder? AppAt(ISymbol symbol, List<AppAssignment> assignments, InvocationExpressionSyntax call)
  {
    RoslynSyntaxNode? closure = call.Ancestors().FirstOrDefault(IsClosure);
    TextSpan scope = closure?.Span ?? call.SyntaxTree.GetRoot().FullSpan;
    int position = call.SpanStart;

    AppAssignment? last = null;
    foreach (AppAssignment assignment in assignments)
    {
      if (assignment.Tree == call.SyntaxTree
        && assignment.Position >= scope.Start
        && assignment.Position <= position
        && (last is null || assignment.Position > last.Position))
      {
        last = assignment;
      }
    }

    if (last is not null)
      return last.App;

    IrAppBuilder? only = assignments[0].App;
    if (!assignments.TrueForAll(assignment => ReferenceEquals(assignment.App, only)))
      return null;

    return HasUnrecordedWrite(symbol, assignments, call.SyntaxTree.GetRoot(CancellationToken)) ? null : only;
  }

  private bool HasUnrecordedWrite(ISymbol symbol, List<AppAssignment> assignments, RoslynSyntaxNode root)
  {
    foreach (RoslynSyntaxNode node in root.DescendantNodes())
    {
      CancellationToken.ThrowIfCancellationRequested();

      switch (node)
      {
        case VariableDeclaratorSyntax declarator when declarator.Identifier.ValueText == symbol.Name:
          if (declarator.Initializer is null || IsNullLiteral(declarator.Initializer.Value) || IsRecorded(assignments, declarator))
            continue;

          if (SymbolEqualityComparer.Default.Equals(SemanticModel.GetDeclaredSymbol(declarator, CancellationToken), symbol))
            return true;

          break;

        case IdentifierNameSyntax identifier when identifier.Identifier.ValueText == symbol.Name:
          RoslynSyntaxNode? write = WriteOf(identifier);
          if (write is null || IsRecorded(assignments, write))
            continue;

          if (write is AssignmentExpressionSyntax { Right: ExpressionSyntax right } && IsNullLiteral(right))
            continue;

          if (SymbolEqualityComparer.Default.Equals(SemanticModel.GetSymbolInfo(identifier, CancellationToken).Symbol, symbol))
            return true;

          break;
      }
    }

    return false;
  }

  private static RoslynSyntaxNode? WriteOf(IdentifierNameSyntax identifier)
  {
    RoslynSyntaxNode target = identifier;
    if (target.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Name == target)
      target = memberAccess;

    while (true)
    {
      switch (target.Parent)
      {
        case ParenthesizedExpressionSyntax parenthesized:
          target = parenthesized;
          continue;

        case ArgumentSyntax { Parent: TupleExpressionSyntax tuple }:
          target = tuple;
          continue;

        case AssignmentExpressionSyntax assignment when assignment.Left == target:
          return assignment;

        case ArgumentSyntax argument when !argument.RefKindKeyword.IsKind(SyntaxKind.None) && !argument.RefKindKeyword.IsKind(SyntaxKind.InKeyword):
          return argument;

        default:
          return null;
      }
    }
  }

  private static bool IsRecorded(List<AppAssignment> assignments, RoslynSyntaxNode write) =>
    assignments.Exists(recorded => recorded.Tree == write.SyntaxTree && recorded.Position == write.Span.End);

  private static bool IsNullLiteral(ExpressionSyntax expression) => expression switch
  {
    ParenthesizedExpressionSyntax parenthesized => IsNullLiteral(parenthesized.Expression),
    PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression) => IsNullLiteral(postfix.Operand),
    CastExpressionSyntax cast => IsNullLiteral(cast.Expression),
    DefaultExpressionSyntax => true,
    _ => expression.IsKind(SyntaxKind.NullLiteralExpression) || expression.IsKind(SyntaxKind.DefaultLiteralExpression)
  };

  private void RecordAssignment(ISymbol symbol, RoslynSyntaxNode node, object? value)
  {
    IrAppBuilder? app = AsAppBuilder(value);
    if (!AppAssignments.TryGetValue(symbol, out List<AppAssignment>? assignments))
    {
      if (app is null)
        return;

      assignments = [];
      AppAssignments[symbol] = assignments;
    }

    assignments.Add(new AppAssignment(node.SyntaxTree, node.Span.End, app));
  }

  private static bool IsClosure(RoslynSyntaxNode node) =>
    node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;

  private static IrAppBuilder? AsAppBuilder(object? value) => value switch
  {
    BuiltAppMarker marker => (IrAppBuilder)marker.Builder,
    IrAppBuilder builder => builder,
    _ => null
  };
}
