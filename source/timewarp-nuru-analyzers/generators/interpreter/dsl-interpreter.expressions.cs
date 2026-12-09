#region Purpose
// Expression evaluation and dispatch core for the DSL interpreter.
#endregion

#region Design
// Dispatch is by method name, so a name the DSL shares with other APIs must also be checked
// semantically. CreateBuilder is the entry point: only TimeWarp.Nuru.NuruApp.CreateBuilder starts
// an IR app. WebApplication.CreateBuilder and other CreateBuilder calls in the same method body are
// not Nuru, so their chains (builder.Services.AddMcpServer()...) and Build() are ignored instead of
// failing with NURU_S999. When the CreateBuilder call does not bind, the check falls back to the syntax
// `NuruApp.CreateBuilder(...)`.
// - ResolveIdentifier pre-caches a null sentinel before evaluating a declaration's initializer. The cache
//   doubles as the cycle guard: self- or mutually-referential declarations (such as the mid-typing `var x =
//   x;`) would otherwise recurse forever and kill the analyzer host with an uncatchable
//   StackOverflowException.
// - Identifier resolution traces back to the declaration, so captured variables from outer scopes (lambdas)
//   work, and static or instance fields are resolved by finding assignments in the containing type (for
//   example a field assigned in a Setup method and used elsewhere).
// - An unknown method on a Nuru builder receiver fails fast; a non-builder receiver (Console.WriteLine, etc.)
//   is ignored. Builder detection uses the semantic model to resolve the method's containing type, which must
//   be a known DSL type in the TimeWarp.Nuru namespace.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class DslInterpreter
{
  private object? EvaluateExpression(ExpressionSyntax expression)
  {
    return expression switch
    {
      InvocationExpressionSyntax invocation => EvaluateInvocation(invocation),
      MemberAccessExpressionSyntax memberAccess => EvaluateMemberAccess(memberAccess),
      IdentifierNameSyntax identifier => ResolveIdentifier(identifier),
      AwaitExpressionSyntax awaitExpr => EvaluateExpression(awaitExpr.Expression),
      ParenthesizedExpressionSyntax parenthesized => EvaluateExpression(parenthesized.Expression),
      PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        => EvaluateExpression(postfix.Operand),
      AssignmentExpressionSyntax assignment => EvaluateAssignment(assignment),
      _ => null
    };
  }

  private object? EvaluateAssignment(AssignmentExpressionSyntax assignment)
  {
    object? value = EvaluateExpression(assignment.Right);

    ISymbol? leftSymbol = SemanticModel.GetSymbolInfo(assignment.Left).Symbol;
    if (leftSymbol is not null && value is not null)
    {
      VariableState[leftSymbol] = value;
    }

    if (leftSymbol is not null)
      RecordAssignment(leftSymbol, assignment, value);

    return value;
  }

  private object? EvaluateInvocation(InvocationExpressionSyntax invocation)
  {
    object? receiver = invocation.Expression switch
    {
      MemberAccessExpressionSyntax memberAccess => EvaluateExpression(memberAccess.Expression),
      _ => null
    };

    string? methodName = GetMethodName(invocation);
    if (methodName is null)
      return null;

    return DispatchMethodCall(invocation, receiver, methodName);
  }

  private object? EvaluateMemberAccess(MemberAccessExpressionSyntax memberAccess)
  {
    return EvaluateExpression(memberAccess.Expression);
  }

  private object? ResolveIdentifier(IdentifierNameSyntax identifier)
  {
    ISymbol? symbol = SemanticModel.GetSymbolInfo(identifier).Symbol;
    if (symbol is null)
      return null;

    if (VariableState.TryGetValue(symbol, out object? cached))
      return cached;

    VariableState[symbol] = null;

    if (symbol is ILocalSymbol localSymbol)
    {
      SyntaxReference? syntaxRef = localSymbol.DeclaringSyntaxReferences.FirstOrDefault();
      if (syntaxRef?.GetSyntax(CancellationToken) is VariableDeclaratorSyntax declarator
          && declarator.Initializer?.Value is { } initializer)
      {
        object? value = EvaluateExpression(initializer);

        VariableState[symbol] = value;
        return value;
      }
    }
    else if (symbol is IFieldSymbol fieldSymbol)
    {
      object? value = FindFieldAssignmentInContainingType(fieldSymbol);
      if (value is not null)
      {
        VariableState[symbol] = value;
        return value;
      }
    }

    return null;
  }

  private object? FindFieldAssignmentInContainingType(IFieldSymbol field)
  {
    INamedTypeSymbol? containingType = field.ContainingType;
    if (containingType is null)
      return null;

    foreach (SyntaxReference syntaxRef in containingType.DeclaringSyntaxReferences)
    {
      RoslynSyntaxNode typeSyntax = syntaxRef.GetSyntax(CancellationToken);

      foreach (AssignmentExpressionSyntax assignment in typeSyntax.DescendantNodes()
        .OfType<AssignmentExpressionSyntax>())
      {
        if (IsAssignmentToField(assignment, field))
        {
          object? value = EvaluateExpression(assignment.Right);
          if (value is not null)
            return value;
        }
      }
    }

    return null;
  }

  private bool IsAssignmentToField(AssignmentExpressionSyntax assignment, IFieldSymbol field)
  {
    ISymbol? leftSymbol = SemanticModel.GetSymbolInfo(assignment.Left).Symbol;
    if (leftSymbol is null)
      return false;

    return SymbolEqualityComparer.Default.Equals(leftSymbol, field);
  }

  private object? DispatchMethodCall(
    InvocationExpressionSyntax invocation,
    object? receiver,
    string methodName)
  {
    return methodName switch
    {
      "CreateBuilder" when IsNuruAppCreateBuilder(invocation) => CreateNewAppBuilder(),

      "Map" when IsGenericMapCall(invocation) => DispatchMapEndpoint(invocation, receiver),

      "Map" => DispatchMap(invocation, receiver),

      "WithGroupPrefix" => DispatchWithGroupPrefix(invocation, receiver),

      "WithHandler" => DispatchWithHandler(invocation, receiver),

      "WithDescription" => DispatchWithDescription(invocation, receiver),

      "AsQuery" => DispatchAsQuery(receiver),

      "AsCommand" => DispatchAsCommand(receiver),

      "AsIdempotentCommand" => DispatchAsIdempotentCommand(receiver),

      "LocalOnly" => DispatchLocalOnly(receiver),

      "Exclusive" => DispatchExclusive(receiver),

      "Done" => DispatchDone(invocation, receiver),

      "Build" => DispatchBuild(invocation, receiver),

      "WithName" => DispatchWithName(invocation, receiver),

      "WithAiPrompt" => DispatchWithAiPrompt(invocation, receiver),

      "ConfigureHelp" => DispatchConfigureHelp(invocation, receiver),

      "AddRepl" => DispatchAddRepl(invocation, receiver),

      "AddConfiguration" => DispatchAddConfiguration(receiver),

      "AddCheckUpdatesRoute" => DispatchAddCheckUpdatesRoute(receiver),

      "AddMcpRoute" => DispatchAddMcpRoute(invocation, receiver),

      "AddServeRoute" => DispatchAddServeRoute(invocation, receiver),

      "ConfigureServices" => DispatchConfigureServices(invocation, receiver),

      "AddBehavior" => DispatchAddBehavior(invocation, receiver),

      "UseTerminal" => DispatchUseTerminal(receiver),

      "UseTelemetry" => DispatchUseTelemetry(invocation, receiver),

      "UseMicrosoftDependencyInjection" => DispatchUseMicrosoftDependencyInjection(receiver),

      "UseDirectInvoke" => DispatchUseDirectInvoke(receiver),

      "UseVerbatimRendererOutput" => DispatchUseVerbatimRendererOutput(receiver),

      "UseProblemRendererForErrors" => DispatchUseProblemRendererForErrors(receiver),

      "EnableCompletion" => DispatchEnableCompletion(receiver),

      "AddTypeConverter" => DispatchAddTypeConverter(invocation, receiver),

      "WithAlias" => DispatchWithAlias(invocation, receiver),

      "WithExample" => DispatchWithExample(invocation, receiver),

      "Implements" => DispatchImplements(invocation, receiver),

      "DiscoverEndpoints" => DispatchDiscoverEndpoints(invocation, receiver),

      "RunAsync" => DispatchRunAsyncCall(invocation, receiver),

      "RunReplAsync" => DispatchRunReplAsyncCall(invocation, receiver),

      _ => HandleNonDslMethod(invocation, receiver, methodName)
    };
  }

  private static IrAppBuilder CreateNewAppBuilder() => new();

  private bool IsNuruAppCreateBuilder(InvocationExpressionSyntax invocation)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(invocation, CancellationToken);
    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

    if (methodSymbol is null)
      return CreateBuilderLocator.IsPotentialMatch(invocation);

    INamedTypeSymbol? containingType = methodSymbol.ContainingType;
    return containingType is { Name: "NuruApp" }
      && containingType.ContainingNamespace?.ToDisplayString() == "TimeWarp.Nuru";
  }

  private static object? HandleNonDslMethod(
    InvocationExpressionSyntax invocation,
    object? receiver,
    string methodName)
  {
    if (receiver is IIrRouteSource or IIrRouteBuilder or IIrGroupBuilder or IIrAppBuilder)
    {
      throw new InvalidOperationException(
        $"Unrecognized DSL method: {methodName}. " +
        $"Location: {invocation.GetLocation().GetLineSpan()}");
    }

    return null;
  }

  private bool IsDslBuilderMethod(InvocationExpressionSyntax invocation)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(invocation, CancellationToken);

    if (symbolInfo.Symbol is not IMethodSymbol methodSymbol)
      return false;

    INamedTypeSymbol? containingType = methodSymbol.ContainingType;
    if (containingType is null)
      return false;

    string? namespaceName = containingType.ContainingNamespace?.ToDisplayString();
    if (namespaceName is not "TimeWarp.Nuru" and not "TimeWarp.Nuru.Generators")
      return false;

    string typeName = containingType.Name;
    return typeName is "NuruAppBuilder"
        or "EndpointBuilder" or "GroupBuilder" or "GroupEndpointBuilder"
        or "NestedCompiledRouteBuilder" or "NuruApp";
  }

  private static bool IsGenericMapCall(InvocationExpressionSyntax invocation)
  {
    if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
    {
      return memberAccess.Name is GenericNameSyntax;
    }

    return false;
  }
}
