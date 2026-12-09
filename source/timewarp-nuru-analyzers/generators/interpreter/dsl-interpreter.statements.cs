#region Purpose
// Entry-point extraction and statement processing for the DSL interpreter.
#endregion

#region Design
// - Entry-point extraction traces the receiver of RunAsync or RunReplAsync back through variable declarations
//   with the semantic model; no block walking is needed.
// - Both branches of an if are walked: the generator sees every app the code can build. Local functions are
//   their own scope and are not walked as part of the enclosing block. Catch and finally blocks are processed
//   as well as the try block.
// - A return statement is evaluated for its side effects so the `return await app.RunAsync(...)` pattern is
//   intercepted.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed partial class DslInterpreter
{
  public ExtractionResult ExtractFromEntryPointCall(InvocationExpressionSyntax invocationExpressionSyntax, bool isReplCall)
  {
    ArgumentNullException.ThrowIfNull(invocationExpressionSyntax);

    VariableState = [with(SymbolEqualityComparer.Default)];
    BuiltApps = [];
    BuildCalls = [];
    CollectedDiagnostics = [];
    BoundEntryPointCalls = [];
    AppAssignments = [with(SymbolEqualityComparer.Default)];

    try
    {
      if (invocationExpressionSyntax.Expression is not MemberAccessExpressionSyntax memberAccessExpressionSyntax)
        return ExtractionResult.EmptyExtractionResult;

      ExpressionSyntax receiverExpressionSyntax = memberAccessExpressionSyntax.Expression;

      object? result = EvaluateExpression(receiverExpressionSyntax);

      IrAppBuilder? irAppBuilder = result switch
      {
        BuiltAppMarker builtAppMarker => (IrAppBuilder)builtAppMarker.IrAppBuilder,
        IrAppBuilder builderIrAppBuilder => builderIrAppBuilder,
        _ => null
      };

      if (irAppBuilder is null)
        return ExtractionResult.EmptyExtractionResult;

      InterceptSiteModel? interceptSiteModel = InterceptSiteExtractor.Extract(SemanticModel, invocationExpressionSyntax);
      if (interceptSiteModel is not null)
      {
        string methodName = isReplCall ? "RunReplAsync" : "RunAsync";
        irAppBuilder.AddInterceptSite(methodName, interceptSiteModel);
      }

      AppModel appModel = irAppBuilder.FinalizeModel();
      return new ExtractionResult(appModel, [.. CollectedDiagnostics]);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      CollectedDiagnostics.Add(CreateDiagnosticFromException(exception, invocationExpressionSyntax.GetLocation()));
      return new ExtractionResult(null, [.. CollectedDiagnostics]);
    }
  }

  [Obsolete("Use ExtractFromEntryPointCall instead")]
  public ExtractionResult ExtractFromRunAsyncCall(InvocationExpressionSyntax runAsyncInvocationExpressionSyntax) =>
    ExtractFromEntryPointCall(runAsyncInvocationExpressionSyntax, isReplCall: false);

  private void ProcessBlock(BlockSyntax blockSyntax)
  {
    foreach (StatementSyntax statementSyntax in blockSyntax.Statements)
    {
      CancellationToken.ThrowIfCancellationRequested();
      ProcessStatement(statementSyntax);
    }
  }

  private void ProcessStatement(StatementSyntax statementSyntax)
  {
    switch (statementSyntax)
    {
      case LocalDeclarationStatementSyntax localDeclarationStatementSyntax:
        ProcessLocalDeclaration(localDeclarationStatementSyntax);
        break;

      case ExpressionStatementSyntax expressionStatementSyntax:
        ProcessExpressionStatement(expressionStatementSyntax);
        break;

      case ReturnStatementSyntax returnStatementSyntax:
        ProcessReturnStatement(returnStatementSyntax);
        break;

      case TryStatementSyntax tryStatementSyntax:
        ProcessBlock(tryStatementSyntax.Block);

        foreach (CatchClauseSyntax catchClauseSyntax in tryStatementSyntax.Catches)
        {
          ProcessBlock(catchClauseSyntax.Block);
        }

        if (tryStatementSyntax.Finally is not null)
        {
          ProcessBlock(tryStatementSyntax.Finally.Block);
        }

        break;

      case BlockSyntax nestedBlockSyntax:
        ProcessBlock(nestedBlockSyntax);
        break;

      case IfStatementSyntax ifStatementSyntax:
        ProcessStatement(ifStatementSyntax.Statement);
        if (ifStatementSyntax.Else is not null)
          ProcessStatement(ifStatementSyntax.Else.Statement);
        break;

      case CommonForEachStatementSyntax commonForEachStatementSyntax:
        ProcessStatement(commonForEachStatementSyntax.Statement);
        break;

      case ForStatementSyntax forStatementSyntax:
        ProcessStatement(forStatementSyntax.Statement);
        break;

      case WhileStatementSyntax whileStatementSyntax:
        ProcessStatement(whileStatementSyntax.Statement);
        break;

      case DoStatementSyntax doStatementSyntax:
        ProcessStatement(doStatementSyntax.Statement);
        break;

      case UsingStatementSyntax usingStatementSyntax:
        if (usingStatementSyntax.Declaration is not null)
          ProcessVariableDeclaration(usingStatementSyntax.Declaration);
        ProcessStatement(usingStatementSyntax.Statement);
        break;

      case LockStatementSyntax lockStatementSyntax:
        ProcessStatement(lockStatementSyntax.Statement);
        break;

      case FixedStatementSyntax fixedStatementSyntax:
        ProcessStatement(fixedStatementSyntax.Statement);
        break;

      case CheckedStatementSyntax checkedStatementSyntax:
        ProcessBlock(checkedStatementSyntax.Block);
        break;

      case UnsafeStatementSyntax unsafeStatementSyntax:
        ProcessBlock(unsafeStatementSyntax.Block);
        break;

      case LabeledStatementSyntax labeledStatementSyntax:
        ProcessStatement(labeledStatementSyntax.Statement);
        break;

      case SwitchStatementSyntax switchStatementSyntax:
        foreach (SwitchSectionSyntax switchSectionSyntax in switchStatementSyntax.Sections)
        {
          foreach (StatementSyntax sectionStatementSyntax in switchSectionSyntax.Statements)
            ProcessStatement(sectionStatementSyntax);
        }

        break;

      default:
        break;
    }
  }

  private void ProcessReturnStatement(ReturnStatementSyntax returnStatementSyntax)
  {
    if (returnStatementSyntax.Expression is not null)
    {
      EvaluateExpression(returnStatementSyntax.Expression);
    }
  }

  private void ProcessLocalDeclaration(LocalDeclarationStatementSyntax localDeclarationStatementSyntax) =>
    ProcessVariableDeclaration(localDeclarationStatementSyntax.Declaration);

  private void ProcessVariableDeclaration(VariableDeclarationSyntax variableDeclarationSyntax)
  {
    foreach (VariableDeclaratorSyntax variableDeclaratorSyntax in variableDeclarationSyntax.Variables)
    {
      if (variableDeclaratorSyntax.Initializer?.Value is null)
        continue;

      ISymbol? symbol = SemanticModel.GetDeclaredSymbol(variableDeclaratorSyntax);
      if (symbol is null)
        continue;

      object? value = EvaluateExpression(variableDeclaratorSyntax.Initializer.Value);

      VariableState[symbol] = value;
      RecordAssignment(symbol, variableDeclaratorSyntax, value);

      IrAppBuilder? irAppBuilder = value switch
      {
        IrAppBuilder builderIrAppBuilder => builderIrAppBuilder,
        BuiltAppMarker builtAppMarker => (IrAppBuilder)builtAppMarker.IrAppBuilder,
        _ => null
      };

      irAppBuilder?.SetVariableName(variableDeclaratorSyntax.Identifier.Text);
    }
  }

  private void ProcessExpressionStatement(ExpressionStatementSyntax expressionStatementSyntax)
  {
    EvaluateExpression(expressionStatementSyntax.Expression);
  }
}
