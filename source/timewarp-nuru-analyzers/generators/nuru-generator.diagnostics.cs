#region Purpose
// Compile-time warning reporting for unintercepted entry points and logger configuration (NuruGenerator
// partial).
#endregion

#region Design
// - NURU_I001 skips calls traced to any app, including apps excluded by errors at an endpoint or without
//   a location. An extraction error can prevent tracing, so calls in its EntryPointScope also stay quiet.
// - NURU_H007 checks logging across all traced apps, including those excluded from emission.
// - Logging counts as configured by AddLogging or by telemetry logging, the same two sources
//   InterceptorEmitter picks the logger factory from.
// - Behavior constructors, delegate and method handler parameters, endpoint handler constructors and
//   registered service constructors all get a NullLogger without logging, so all of them are checked for
//   NURU_H007.
// - NURU_H007 warns once per logger category, because a route can appear both in an app's routes and in the
//   endpoint list; it has no location because the model carries none.
#endregion

namespace TimeWarp.Nuru.Generators;

using RoslynSyntaxNode = Microsoft.CodeAnalysis.SyntaxNode;

public sealed partial class NuruGenerator : IIncrementalGenerator
{
  private static void ReportRunAsyncDiagnostics
  (
    SourceProductionContext sourceProductionContext,
    ImmutableArray<RunAsyncCall> calls,
    GeneratorModelWithDiagnostics? generatorModelWithDiagnostics
  )
  {
    if (calls.IsEmpty)
      return;

    HashSet<Location> errorScopes = [];
    foreach (Diagnostic diagnostic in generatorModelWithDiagnostics?.Diagnostics ?? [])
    {
      if (diagnostic.Severity != DiagnosticSeverity.Error || diagnostic.Location.SourceTree is not SyntaxTree syntaxTree)
        continue;

      RoslynSyntaxNode syntaxNode = syntaxTree.GetRoot(sourceProductionContext.CancellationToken).FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
      errorScopes.Add(RunAsyncLocator.EntryPointScope(syntaxNode).GetLocation());
    }

    foreach (RunAsyncCall runAsyncCall in calls)
    {
      if (runAsyncCall.IsDiscardedAtTopLevel)
      {
        sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
          DiagnosticDescriptors.DiscardedRunAsyncDiagnosticDescriptor, runAsyncCall.Location));
      }

      if (runAsyncCall.InterceptSiteModel is not null && generatorModelWithDiagnostics?.TracedRunAsyncSites.Contains((runAsyncCall.MethodName, runAsyncCall.InterceptSiteModel)) == true)
        continue;

      if (errorScopes.Contains(runAsyncCall.ScopeLocation))
        continue;

      sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.RunAsyncNotInterceptedDiagnosticDescriptor,
        runAsyncCall.Location,
        runAsyncCall.ReceiverText,
        runAsyncCall.MethodName));
    }
  }

  private static void ReportLoggerWithoutConfigurationWarnings(SourceProductionContext sourceProductionContext, GeneratorModel generatorModel)
  {
    IEnumerable<string> loggerSiteTypes = generatorModel.AllBehaviors
      .SelectMany(behaviorDefinition => behaviorDefinition.ConstructorDependenciesEquatableArray)
      .Concat(generatorModel.AllRoutes.SelectMany(routeDefinition =>
        routeDefinition.HandlerDefinition.ServiceParameters.Concat(routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray)))
      .Select(parameterBinding => parameterBinding.ParameterTypeName)
      .Concat(generatorModel.AllServices.SelectMany(serviceDefinition =>
        serviceDefinition.ConstructorParametersEquatableArray.Select(constructorParameter => constructorParameter.TypeName)
          .Concat(serviceDefinition.ConstructorDependencyTypesEquatableArray)));

    HashSet<string> reportedCategories = [with(StringComparer.Ordinal)];
    foreach (string typeName in loggerSiteTypes)
    {
      if (!LoggerExpressions.IsLoggingServiceType(typeName)
        || LoggerExpressions.IsLoggerFactoryType(typeName))
      {
        continue;
      }

      string category = LoggerExpressions.GetCategoryTypeName(typeName);
      if (!reportedCategories.Add(category))
        continue;

      sourceProductionContext.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.LoggerInjectedWithoutConfigurationDiagnosticDescriptor,
        Location.None,
        category));
    }
  }
}
