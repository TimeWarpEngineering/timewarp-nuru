#region Purpose
// Expression evaluation and dispatch core for the DSL interpreter.
#endregion

#region Design
// Recursive evaluation of the right side must also bind in this declaration's file.
// Check the declaring type once before dispatching by name. Keep the syntax fallback for an
// unresolved NuruApp.CreateBuilder while the consumer is editing a chain.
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
  private object? EvaluateExpression(ExpressionSyntax expressionSyntax)
  {
    object? value = expressionSyntax switch
    {
      InvocationExpressionSyntax invocationExpressionSyntax => EvaluateInvocation(invocationExpressionSyntax),
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => EvaluateMemberAccess(memberAccessExpressionSyntax),
      IdentifierNameSyntax identifierNameSyntax => ResolveIdentifier(identifierNameSyntax),
      AwaitExpressionSyntax awaitExpressionSyntax => EvaluateExpression(awaitExpressionSyntax.Expression),
      ParenthesizedExpressionSyntax parenthesizedExpressionSyntax => EvaluateExpression(parenthesizedExpressionSyntax.Expression),
      PostfixUnaryExpressionSyntax postfixUnaryExpressionSyntax when postfixUnaryExpressionSyntax.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        => EvaluateExpression(postfixUnaryExpressionSyntax.Operand),
      AssignmentExpressionSyntax assignmentExpressionSyntax => EvaluateAssignment(assignmentExpressionSyntax),
      _ => null
    };

    if (value is IrRouteBuilder irRouteBuilder &&
        SemanticModel.GetConversion(expressionSyntax, CancellationToken).MethodSymbol is
          { Name: "op_Implicit", ContainingType.Name: "EndpointBuilder" })
    {
      return TryDoneRoute(expressionSyntax, irRouteBuilder);
    }

    return value;
  }

  private object? EvaluateAssignment(AssignmentExpressionSyntax assignmentExpressionSyntax)
  {
    object? value = EvaluateExpression(assignmentExpressionSyntax.Right);

    ISymbol? leftSymbol = SemanticModel.GetSymbolInfo(assignmentExpressionSyntax.Left).Symbol;
    if (leftSymbol is not null && value is not null)
    {
      VariableState[leftSymbol] = value;
    }

    if (leftSymbol is not null)
      RecordAssignment(leftSymbol, assignmentExpressionSyntax, value);

    return value;
  }

  private object? EvaluateInvocation(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    object? receiver = invocationExpressionSyntax.Expression switch
    {
      MemberAccessExpressionSyntax memberAccessExpressionSyntax => EvaluateExpression(memberAccessExpressionSyntax.Expression),
      _ => null
    };

    string? methodName = GetMethodName(invocationExpressionSyntax);
    if (methodName is null)
      return null;

    return DispatchMethodCall(invocationExpressionSyntax, receiver, methodName);
  }

  private object? EvaluateMemberAccess(MemberAccessExpressionSyntax memberAccessExpressionSyntax)
  {
    object? receiver = EvaluateExpression(memberAccessExpressionSyntax.Expression);
    if (receiver is IrRouteBuilder irRouteBuilder && memberAccessExpressionSyntax.Name.Identifier.ValueText == "Builder"
        && SemanticModel.GetSymbolInfo(memberAccessExpressionSyntax, CancellationToken).Symbol is IPropertySymbol
          { ContainingType.Name: "EndpointBuilder" })
    {
      return TryDoneRoute(memberAccessExpressionSyntax, irRouteBuilder);
    }

    return receiver;
  }

  private object? ResolveIdentifier(IdentifierNameSyntax identifierNameSyntax)
  {
    ISymbol? symbol = SemanticModel.GetSymbolInfo(identifierNameSyntax).Symbol;
    if (symbol is null)
      return null;

    if (VariableState.TryGetValue(symbol, out object? cached))
      return cached;

    VariableState[symbol] = null;

    if (symbol is ILocalSymbol localSymbol)
    {
      SyntaxReference? syntaxReference = localSymbol.DeclaringSyntaxReferences.FirstOrDefault();
      if (syntaxReference?.GetSyntax(CancellationToken) is VariableDeclaratorSyntax variableDeclaratorSyntax
          && variableDeclaratorSyntax.Initializer?.Value is { } initializerExpressionSyntax)
      {
        object? value = EvaluateExpression(initializerExpressionSyntax);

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

  private object? FindFieldAssignmentInContainingType(IFieldSymbol fieldSymbol)
  {
    INamedTypeSymbol? containingNamedTypeSymbol = fieldSymbol.ContainingType;
    if (containingNamedTypeSymbol is null)
      return null;

    foreach (SyntaxReference syntaxReference in containingNamedTypeSymbol.DeclaringSyntaxReferences)
    {
      RoslynSyntaxNode typeSyntaxNode = syntaxReference.GetSyntax(CancellationToken);

      SemanticModel previousSemanticModel = SemanticModel;
      try
      {
        SemanticModel = previousSemanticModel.ForNode(typeSyntaxNode);
        foreach (AssignmentExpressionSyntax assignmentExpressionSyntax in typeSyntaxNode.DescendantNodes()
          .OfType<AssignmentExpressionSyntax>())
        {
          if (IsAssignmentToField(assignmentExpressionSyntax, fieldSymbol))
          {
            object? value = EvaluateExpression(assignmentExpressionSyntax.Right);
            if (value is not null)
              return value;
          }
        }
      }
      finally
      {
        SemanticModel = previousSemanticModel;
      }
    }

    return null;
  }

  private bool IsAssignmentToField(AssignmentExpressionSyntax assignmentExpressionSyntax, IFieldSymbol fieldSymbol)
  {
    ISymbol? leftSymbol = SemanticModel.GetSymbolInfo(assignmentExpressionSyntax.Left).Symbol;
    if (leftSymbol is null)
      return false;

    return SymbolEqualityComparer.Default.Equals(leftSymbol, fieldSymbol);
  }

  private object? DispatchMethodCall(
    InvocationExpressionSyntax invocationExpressionSyntax,
    object? receiver,
    string methodName)
  {
    if (!IsDslBuilderMethod(invocationExpressionSyntax))
      return HandleNonDslMethod(invocationExpressionSyntax, receiver, methodName);

    if (receiver is IrRouteBuilder irRouteBuilder && methodName is "Map" or "EnableCompletion")
      receiver = TryDoneRoute(invocationExpressionSyntax, irRouteBuilder);

    return methodName switch
    {
      "CreateBuilder" => CreateNewAppBuilder(),

      "Map" when IsGenericMapCall(invocationExpressionSyntax) => DispatchMapEndpoint(invocationExpressionSyntax, receiver),

      "Map" => DispatchMap(invocationExpressionSyntax, receiver),

      "WithGroupPrefix" => DispatchWithGroupPrefix(invocationExpressionSyntax, receiver),

      "WithHandler" => DispatchWithHandler(invocationExpressionSyntax, receiver),

      "WithDescription" => DispatchWithDescription(invocationExpressionSyntax, receiver),

      "AsQuery" => DispatchAsQuery(receiver),

      "AsCommand" => DispatchAsCommand(receiver),

      "AsIdempotentCommand" => DispatchAsIdempotentCommand(receiver),

      "LocalOnly" => DispatchLocalOnly(receiver),

      "Exclusive" => DispatchExclusive(receiver),

      "Done" => DispatchDone(invocationExpressionSyntax, receiver),

      "Build" => DispatchBuild(invocationExpressionSyntax, receiver),

      "WithName" => DispatchWithName(invocationExpressionSyntax, receiver),

      "WithAiPrompt" => DispatchWithAiPrompt(invocationExpressionSyntax, receiver),

      "ConfigureHelp" => DispatchConfigureHelp(invocationExpressionSyntax, receiver),

      "AddRepl" => DispatchAddRepl(invocationExpressionSyntax, receiver),

      "AddConfiguration" => DispatchAddConfiguration(receiver),

      "AddCheckUpdatesRoute" => DispatchAddCheckUpdatesRoute(receiver),

      "AddMcpRoute" => DispatchAddMcpRoute(invocationExpressionSyntax, receiver),

      "AddServeRoute" => DispatchAddServeRoute(invocationExpressionSyntax, receiver),

      "ConfigureServices" => DispatchConfigureServices(invocationExpressionSyntax, receiver),

      "AddBehavior" => DispatchAddBehavior(invocationExpressionSyntax, receiver),

      "UseTerminal" => DispatchUseTerminal(receiver),

      "UseTelemetry" => DispatchUseTelemetry(invocationExpressionSyntax, receiver),

      "UseMicrosoftDependencyInjection" => DispatchUseMicrosoftDependencyInjection(receiver),

      "UseDirectInvoke" => DispatchUseDirectInvoke(receiver),

      "UseVerbatimRendererOutput" => DispatchUseVerbatimRendererOutput(receiver),

      "UseProblemRendererForErrors" => DispatchUseProblemRendererForErrors(receiver),

      "EnableCompletion" => DispatchEnableCompletion(receiver),

      "AddTypeConverter" => DispatchAddTypeConverter(invocationExpressionSyntax, receiver),

      "WithAlias" => DispatchWithAlias(invocationExpressionSyntax, receiver),

      "WithExample" => DispatchWithExample(invocationExpressionSyntax, receiver),

      "Implements" => DispatchImplements(invocationExpressionSyntax, receiver),

      "DiscoverEndpoints" => DispatchDiscoverEndpoints(invocationExpressionSyntax, receiver),

      "RunAsync" => DispatchRunAsyncCall(invocationExpressionSyntax, receiver),

      "RunReplAsync" => DispatchRunReplAsyncCall(invocationExpressionSyntax, receiver),

      _ => HandleNonDslMethod(invocationExpressionSyntax, receiver, methodName)
    };
  }

  private static IrAppBuilder CreateNewAppBuilder() => new();

  private static object? HandleNonDslMethod(
    InvocationExpressionSyntax invocationExpressionSyntax,
    object? receiver,
    string methodName)
  {
    if (receiver is IrRouteSource or IrRouteBuilder)
    {
      throw new InvalidOperationException(
        $"Unrecognized DSL method: {methodName}. " +
        $"Location: {invocationExpressionSyntax.GetLocation().GetLineSpan()}");
    }

    return null;
  }

  private bool IsDslBuilderMethod(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    SymbolInfo symbolInfo = SemanticModel.GetSymbolInfo(invocationExpressionSyntax, CancellationToken);

    IMethodSymbol? methodSymbol = symbolInfo.Symbol as IMethodSymbol
      ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
    if (methodSymbol is null)
      return CreateBuilderLocator.IsPotentialMatch(invocationExpressionSyntax);

    INamedTypeSymbol? containingNamedTypeSymbol = methodSymbol.ContainingType;
    if (containingNamedTypeSymbol is null)
      return false;

    string? namespaceName = containingNamedTypeSymbol.ContainingNamespace?.ToDisplayString();
    if (namespaceName is not "TimeWarp.Nuru" and not "TimeWarp.Nuru.Generators")
      return false;

    string typeName = containingNamedTypeSymbol.Name;
    return typeName is "NuruAppBuilder"
        or "EndpointBuilder" or "GroupBuilder"
        or "NuruApp" or "NuruAppBuilderExtensions" or "NuruAppBuilderCompletionExtensions"
        or "NuruMcpAppBuilderExtensions" or "NuruDaemonAppBuilderExtensions";
  }

  private static bool IsGenericMapCall(InvocationExpressionSyntax invocationExpressionSyntax)
  {
    if (invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax memberAccessExpressionSyntax)
    {
      return memberAccessExpressionSyntax.Name is GenericNameSyntax;
    }

    return false;
  }
}
