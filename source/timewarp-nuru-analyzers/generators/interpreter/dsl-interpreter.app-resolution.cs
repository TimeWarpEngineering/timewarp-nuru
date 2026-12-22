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
  private IrAppBuilder? FindBuiltApp(InvocationExpressionSyntax buildInvocationExpressionSyntax) =>
    BuildCalls.TryGetValue(buildInvocationExpressionSyntax, out IrAppBuilder? irAppBuilder) ? irAppBuilder : null;

  private static RoslynSyntaxNode EnclosingMember(RoslynSyntaxNode syntaxNode) =>
    (RoslynSyntaxNode?)syntaxNode.FirstAncestorOrSelf<MemberDeclarationSyntax>() ?? syntaxNode;

  private void RegisterEntryPointCalls(RoslynSyntaxNode regionSyntaxNode)
  {
    foreach (InvocationExpressionSyntax invocationExpressionSyntax in regionSyntaxNode.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
    {
      CancellationToken.ThrowIfCancellationRequested();

      if (BoundEntryPointCalls.Contains(invocationExpressionSyntax))
        continue;

      if (!RunAsyncLocator.TryGetMemberCall(invocationExpressionSyntax, out SimpleNameSyntax simpleNameSyntax, out ExpressionSyntax receiverExpressionSyntax))
        continue;

      string methodName = simpleNameSyntax.Identifier.ValueText;
      if (methodName is not ("RunAsync" or "RunReplAsync"))
        continue;

      if (SemanticModel.GetSymbolInfo(invocationExpressionSyntax, CancellationToken).Symbol is not IMethodSymbol { ContainingType.Name: "NuruApp" })
        continue;

      if (ResolveBuiltApp(receiverExpressionSyntax, invocationExpressionSyntax) is not IrAppBuilder irAppBuilder)
        continue;

      InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(SemanticModel, invocationExpressionSyntax);
      if (interceptSiteModel is null)
        continue;

      irAppBuilder.AddInterceptSite(methodName, interceptSiteModel);
      BoundEntryPointCalls.Add(invocationExpressionSyntax);
    }
  }

  private IrAppBuilder? ResolveBuiltApp(ExpressionSyntax receiverExpressionSyntax, InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    switch (receiverExpressionSyntax)
    {
      case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
        return ResolveBuiltApp(parenthesizedExpressionSyntax.Expression, callInvocationExpressionSyntax);

      case PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression):
        return ResolveBuiltApp(postfixUnaryExpressionSyntax.Operand, callInvocationExpressionSyntax);

      case InvocationExpressionSyntax invocationExpressionSyntax:
        return FindBuiltApp(invocationExpressionSyntax);

      case IdentifierNameSyntax or MemberAccessExpressionSyntax:
        ISymbol? symbol = SemanticModel.GetSymbolInfo(receiverExpressionSyntax, CancellationToken).Symbol;
        if (symbol is null)
          return null;

        if (AppAssignments.TryGetValue(symbol, out List<AppAssignment>? assignments))
          return AppAt(symbol, assignments, callInvocationExpressionSyntax);

        return VariableState.TryGetValue(symbol, out object? value) ? AsAppBuilder(value) : null;

      default:
        return null;
    }
  }

  private IrAppBuilder? AppAt(ISymbol symbol, List<AppAssignment> assignments, InvocationExpressionSyntax callInvocationExpressionSyntax)
  {
    RoslynSyntaxNode? closureSyntaxNode = callInvocationExpressionSyntax.Ancestors().FirstOrDefault(IsClosure);
    TextSpan scopeTextSpan = closureSyntaxNode?.Span ?? callInvocationExpressionSyntax.SyntaxTree.GetRoot().FullSpan;
    int position = callInvocationExpressionSyntax.SpanStart;

    AppAssignment? lastAppAssignment = null;
    foreach (AppAssignment appAssignment in assignments)
    {
      if (appAssignment.SyntaxTree == callInvocationExpressionSyntax.SyntaxTree
        && appAssignment.Position >= scopeTextSpan.Start
        && appAssignment.Position <= position
        && (lastAppAssignment is null || appAssignment.Position > lastAppAssignment.Position))
      {
        lastAppAssignment = appAssignment;
      }
    }

    if (lastAppAssignment is not null)
      return lastAppAssignment.IrAppBuilder;

    IrAppBuilder? onlyIrAppBuilder = assignments[0].IrAppBuilder;
    if (!assignments.TrueForAll(eachAppAssignment => ReferenceEquals(eachAppAssignment.IrAppBuilder, onlyIrAppBuilder)))
      return null;

    return HasUnrecordedWrite(symbol, assignments, callInvocationExpressionSyntax.SyntaxTree.GetRoot(CancellationToken)) ? null : onlyIrAppBuilder;
  }

  private bool HasUnrecordedWrite(ISymbol symbol, List<AppAssignment> assignments, RoslynSyntaxNode rootSyntaxNode)
  {
    foreach (RoslynSyntaxNode syntaxNode in rootSyntaxNode.DescendantNodes())
    {
      CancellationToken.ThrowIfCancellationRequested();

      switch (syntaxNode)
      {
        case VariableDeclaratorSyntax variableDeclaratorSyntax when variableDeclaratorSyntax.Identifier.ValueText == symbol.Name:
          if (variableDeclaratorSyntax.Initializer is null || IsNullLiteral(variableDeclaratorSyntax.Initializer.Value) || IsRecorded(assignments, variableDeclaratorSyntax))
            continue;

          if (SymbolEqualityComparer.Default.Equals(SemanticModel.GetDeclaredSymbol(variableDeclaratorSyntax, CancellationToken), symbol))
            return true;

          break;

        case IdentifierNameSyntax identifierNameSyntax when identifierNameSyntax.Identifier.ValueText == symbol.Name:
          RoslynSyntaxNode? writeSyntaxNode = WriteOf(identifierNameSyntax);
          if (writeSyntaxNode is null || IsRecorded(assignments, writeSyntaxNode))
            continue;

          if (writeSyntaxNode is AssignmentExpressionSyntax { Right: ExpressionSyntax rightExpressionSyntax } && IsNullLiteral(rightExpressionSyntax))
            continue;

          if (SymbolEqualityComparer.Default.Equals(SemanticModel.GetSymbolInfo(identifierNameSyntax, CancellationToken).Symbol, symbol))
            return true;

          break;
      }
    }

    return false;
  }

  private static RoslynSyntaxNode? WriteOf(IdentifierNameSyntax identifierNameSyntax)
  {
    RoslynSyntaxNode targetSyntaxNode = identifierNameSyntax;
    if (targetSyntaxNode.Parent is MemberAccessExpressionSyntax memberAccessExpressionSyntax && memberAccessExpressionSyntax.Name == targetSyntaxNode)
      targetSyntaxNode = memberAccessExpressionSyntax;

    while (true)
    {
      switch (targetSyntaxNode.Parent)
      {
        case ParenthesizedExpressionSyntax parenthesizedExpressionSyntax:
          targetSyntaxNode = parenthesizedExpressionSyntax;
          continue;

        case ArgumentSyntax { Parent: TupleExpressionSyntax tupleExpressionSyntax }:
          targetSyntaxNode = tupleExpressionSyntax;
          continue;

        case AssignmentExpressionSyntax assignmentExpressionSyntax when assignmentExpressionSyntax.Left == targetSyntaxNode:
          return assignmentExpressionSyntax;

        case ArgumentSyntax argumentSyntax when !argumentSyntax.RefKindKeyword.IsKind(SyntaxKind.None) && !argumentSyntax.RefKindKeyword.IsKind(SyntaxKind.InKeyword):
          return argumentSyntax;

        default:
          return null;
      }
    }
  }

  private static bool IsRecorded(List<AppAssignment> assignments, RoslynSyntaxNode writeSyntaxNode) =>
    assignments.Exists(appAssignment => appAssignment.SyntaxTree == writeSyntaxNode.SyntaxTree && appAssignment.Position == writeSyntaxNode.Span.End);

  private static bool IsNullLiteral(ExpressionSyntax expressionSyntax) => expressionSyntax switch
  {
    ParenthesizedExpressionSyntax parenthesizedExpressionSyntax => IsNullLiteral(parenthesizedExpressionSyntax.Expression),
    PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression) => IsNullLiteral(postfixUnaryExpressionSyntax.Operand),
    CastExpressionSyntax castExpressionSyntax => IsNullLiteral(castExpressionSyntax.Expression),
    DefaultExpressionSyntax => true,
    _ => expressionSyntax.IsKind(SyntaxKind.NullLiteralExpression) || expressionSyntax.IsKind(SyntaxKind.DefaultLiteralExpression)
  };

  private void RecordAssignment(ISymbol symbol, RoslynSyntaxNode syntaxNode, object? value)
  {
    IrAppBuilder? irAppBuilder = AsAppBuilder(value);
    if (!AppAssignments.TryGetValue(symbol, out List<AppAssignment>? assignments))
    {
      if (irAppBuilder is null)
        return;

      assignments = [];
      AppAssignments[symbol] = assignments;
    }

    assignments.Add(new AppAssignment(syntaxNode.SyntaxTree, syntaxNode.Span.End, irAppBuilder));
  }

  private static bool IsClosure(RoslynSyntaxNode syntaxNode) =>
    syntaxNode is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;

  private static IrAppBuilder? AsAppBuilder(object? value) => value switch
  {
    BuiltAppMarker builtAppMarker => (IrAppBuilder)builtAppMarker.IrAppBuilder,
    IrAppBuilder irAppBuilder => irAppBuilder,
    _ => null
  };
}
