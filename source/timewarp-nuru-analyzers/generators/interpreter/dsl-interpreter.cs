#region Purpose
// Semantic DSL interpreter that walks blocks statement-by-statement.
#endregion
#region Design
// This interpreter "executes" the DSL by dispatching method calls to corresponding IR builder methods.
// Block-based processing: takes a BlockSyntax (method body), returns IReadOnlyList<AppModel>
// (multiple apps per block), tracks variable assignments in VariableState, processes statements one by one.
// Key design:
// - Uses SemanticModel for accurate type resolution
// - Evaluates expressions recursively with variable resolution
// - Dispatches to IR builders based on method name
// - Uses marker interfaces (IIrRouteSource, IIrAppBuilder, IIrGroupBuilder, IIrRouteBuilder)
//   for polymorphic dispatch without explicit type enumeration
// - Fails fast on unrecognized DSL methods
// - State (VariableState, BuiltApps, BuildCalls, CollectedDiagnostics, BoundEntryPointCalls, AppAssignments)
//   is reset at the start of every interpretation.
// - CA1859 is suppressed because dispatch methods intentionally return object? to support the different
//   builder types in a fluent chain.
// - Interpret(BlockSyntax) and the top-level statements overload swallow interpretation exceptions (except
//   cancellation) because the diagnostic path is the one that reports to the user; the single-Build()
//   overload converts them to NURU_S999 diagnostics.
// - The single-Build() overload takes a scope that is a method body, the file's top-level statements, or null
//   for an expression-bodied member or initializer. The whole scope is walked so variables, fragmented
//   builder calls and RunAsync() sites are seen, then the app built by that Build() call is returned: a scope
//   can build several apps, so the first app is not necessarily this one.
// - When the walk does not reach the Build() call (an expression lambda, a method argument, a member with no
//   block), the call itself is evaluated with the state the walk produced.
// - DefaultServeIdleTimeoutSeconds must stay in sync with the default in NuruDaemonOptions.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "Polymorphic dispatch pattern requires object? return types")]
public sealed partial class DslInterpreter
{
  private readonly SemanticModel SemanticModel;
  private readonly CancellationToken CancellationToken;

  private Dictionary<ISymbol, object?> VariableState = null!;
  private List<IrAppBuilder> BuiltApps = null!;
  private Dictionary<InvocationExpressionSyntax, IrAppBuilder> BuildCalls = null!;
  private List<Diagnostic> CollectedDiagnostics = null!;

  private HashSet<InvocationExpressionSyntax> BoundEntryPointCalls = null!;
  private Dictionary<ISymbol, List<AppAssignment>> AppAssignments = null!;

  public DslInterpreter(SemanticModel semanticModel, CancellationToken cancellationToken)
  {
    SemanticModel = semanticModel;
    CancellationToken = cancellationToken;
  }

  public IReadOnlyList<AppModel> Interpret(BlockSyntax block)
  {
    ArgumentNullException.ThrowIfNull(block);

    VariableState = [with(SymbolEqualityComparer.Default)];
    BuiltApps = [];
    BuildCalls = [];
    CollectedDiagnostics = [];
    BoundEntryPointCalls = [];
    AppAssignments = [with(SymbolEqualityComparer.Default)];

    try
    {
      ProcessBlock(block);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
    }

    return BuiltApps.ConvertAll(app => app.FinalizeModel());
  }

  public IReadOnlyList<AppModel> InterpretTopLevelStatements(CompilationUnitSyntax compilationUnit)
  {
    ArgumentNullException.ThrowIfNull(compilationUnit);

    VariableState = [with(SymbolEqualityComparer.Default)];
    BuiltApps = [];
    BuildCalls = [];
    CollectedDiagnostics = [];
    BoundEntryPointCalls = [];
    AppAssignments = [with(SymbolEqualityComparer.Default)];

    try
    {
      foreach (MemberDeclarationSyntax member in compilationUnit.Members)
      {
        CancellationToken.ThrowIfCancellationRequested();

        if (member is GlobalStatementSyntax globalStatement)
        {
          ProcessStatement(globalStatement.Statement);
        }
      }
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
    }

    return BuiltApps.ConvertAll(app => app.FinalizeModel());
  }

  public ExtractionResult InterpretBuildCall(RoslynSyntaxNode? scope, InvocationExpressionSyntax buildInvocation)
  {
    ArgumentNullException.ThrowIfNull(buildInvocation);

    VariableState = [with(SymbolEqualityComparer.Default)];
    BuiltApps = [];
    BuildCalls = [];
    CollectedDiagnostics = [];
    BoundEntryPointCalls = [];
    AppAssignments = [with(SymbolEqualityComparer.Default)];

    try
    {
      switch (scope)
      {
        case BlockSyntax block:
          ProcessBlock(block);
          break;

        case CompilationUnitSyntax compilationUnit:
          foreach (MemberDeclarationSyntax member in compilationUnit.Members)
          {
            CancellationToken.ThrowIfCancellationRequested();

            if (member is GlobalStatementSyntax globalStatement)
            {
              ProcessStatement(globalStatement.Statement);
            }
          }

          break;
      }

      if (FindBuiltApp(buildInvocation) is null)
        EvaluateExpression(buildInvocation);

      RegisterEntryPointCalls(scope ?? EnclosingMember(buildInvocation));
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      CollectedDiagnostics.Add(CreateDiagnosticFromException(ex, (scope ?? buildInvocation).GetLocation()));
    }

    AppModel? model = FindBuiltApp(buildInvocation)?.FinalizeModel();
    return new ExtractionResult(model, [.. CollectedDiagnostics]);
  }

  private const int DefaultServeIdleTimeoutSeconds = 600;

  private sealed record AppAssignment(SyntaxTree Tree, int Position, IrAppBuilder? App);

  private sealed class BuiltAppMarker(IIrAppBuilder builder)
  {
    public IIrAppBuilder Builder { get; } = builder;
  }
}
