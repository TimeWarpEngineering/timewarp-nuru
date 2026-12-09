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
  public ExtractionResult ExtractFromEntryPointCall(InvocationExpressionSyntax invocation, bool isReplCall)
  {
    ArgumentNullException.ThrowIfNull(invocation);

    VariableState = [with(SymbolEqualityComparer.Default)];
    BuiltApps = [];
    BuildCalls = [];
    CollectedDiagnostics = [];
    BoundEntryPointCalls = [];
    AppAssignments = [with(SymbolEqualityComparer.Default)];

    try
    {
      if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        return ExtractionResult.Empty;

      ExpressionSyntax receiver = memberAccess.Expression;

      object? result = EvaluateExpression(receiver);

      IrAppBuilder? appBuilder = result switch
      {
        BuiltAppMarker marker => (IrAppBuilder)marker.Builder,
        IrAppBuilder builder => builder,
        _ => null
      };

      if (appBuilder is null)
        return ExtractionResult.Empty;

      InterceptSiteModel? site = InterceptSiteExtractor.Extract(SemanticModel, invocation);
      if (site is not null)
      {
        string methodName = isReplCall ? "RunReplAsync" : "RunAsync";
        appBuilder.AddInterceptSite(methodName, site);
      }

      AppModel model = appBuilder.FinalizeModel();
      return new ExtractionResult(model, [.. CollectedDiagnostics]);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      CollectedDiagnostics.Add(CreateDiagnosticFromException(ex, invocation.GetLocation()));
      return new ExtractionResult(null, [.. CollectedDiagnostics]);
    }
  }

  [Obsolete("Use ExtractFromEntryPointCall instead")]
  public ExtractionResult ExtractFromRunAsyncCall(InvocationExpressionSyntax runAsyncInvocation) =>
    ExtractFromEntryPointCall(runAsyncInvocation, isReplCall: false);

  private void ProcessBlock(BlockSyntax block)
  {
    foreach (StatementSyntax statement in block.Statements)
    {
      CancellationToken.ThrowIfCancellationRequested();
      ProcessStatement(statement);
    }
  }

  private void ProcessStatement(StatementSyntax statement)
  {
    switch (statement)
    {
      case LocalDeclarationStatementSyntax localDecl:
        ProcessLocalDeclaration(localDecl);
        break;

      case ExpressionStatementSyntax exprStmt:
        ProcessExpressionStatement(exprStmt);
        break;

      case ReturnStatementSyntax returnStmt:
        ProcessReturnStatement(returnStmt);
        break;

      case TryStatementSyntax tryStmt:
        ProcessBlock(tryStmt.Block);

        foreach (CatchClauseSyntax catchClause in tryStmt.Catches)
        {
          ProcessBlock(catchClause.Block);
        }

        if (tryStmt.Finally is not null)
        {
          ProcessBlock(tryStmt.Finally.Block);
        }

        break;

      case BlockSyntax nestedBlock:
        ProcessBlock(nestedBlock);
        break;

      case IfStatementSyntax ifStmt:
        ProcessStatement(ifStmt.Statement);
        if (ifStmt.Else is not null)
          ProcessStatement(ifStmt.Else.Statement);
        break;

      case CommonForEachStatementSyntax forEachStmt:
        ProcessStatement(forEachStmt.Statement);
        break;

      case ForStatementSyntax forStmt:
        ProcessStatement(forStmt.Statement);
        break;

      case WhileStatementSyntax whileStmt:
        ProcessStatement(whileStmt.Statement);
        break;

      case DoStatementSyntax doStmt:
        ProcessStatement(doStmt.Statement);
        break;

      case UsingStatementSyntax usingStmt:
        if (usingStmt.Declaration is not null)
          ProcessVariableDeclaration(usingStmt.Declaration);
        ProcessStatement(usingStmt.Statement);
        break;

      case LockStatementSyntax lockStmt:
        ProcessStatement(lockStmt.Statement);
        break;

      case FixedStatementSyntax fixedStmt:
        ProcessStatement(fixedStmt.Statement);
        break;

      case CheckedStatementSyntax checkedStmt:
        ProcessBlock(checkedStmt.Block);
        break;

      case UnsafeStatementSyntax unsafeStmt:
        ProcessBlock(unsafeStmt.Block);
        break;

      case LabeledStatementSyntax labeledStmt:
        ProcessStatement(labeledStmt.Statement);
        break;

      case SwitchStatementSyntax switchStmt:
        foreach (SwitchSectionSyntax section in switchStmt.Sections)
        {
          foreach (StatementSyntax sectionStatement in section.Statements)
            ProcessStatement(sectionStatement);
        }

        break;

      default:
        break;
    }
  }

  private void ProcessReturnStatement(ReturnStatementSyntax returnStmt)
  {
    if (returnStmt.Expression is not null)
    {
      EvaluateExpression(returnStmt.Expression);
    }
  }

  private void ProcessLocalDeclaration(LocalDeclarationStatementSyntax localDecl) =>
    ProcessVariableDeclaration(localDecl.Declaration);

  private void ProcessVariableDeclaration(VariableDeclarationSyntax declaration)
  {
    foreach (VariableDeclaratorSyntax declarator in declaration.Variables)
    {
      if (declarator.Initializer?.Value is null)
        continue;

      ISymbol? symbol = SemanticModel.GetDeclaredSymbol(declarator);
      if (symbol is null)
        continue;

      object? value = EvaluateExpression(declarator.Initializer.Value);

      VariableState[symbol] = value;
      RecordAssignment(symbol, declarator, value);

      IrAppBuilder? appBuilder = value switch
      {
        IrAppBuilder builder => builder,
        BuiltAppMarker marker => (IrAppBuilder)marker.Builder,
        _ => null
      };

      appBuilder?.SetVariableName(declarator.Identifier.Text);
    }
  }

  private void ProcessExpressionStatement(ExpressionStatementSyntax exprStmt)
  {
    EvaluateExpression(exprStmt.Expression);
  }
}
