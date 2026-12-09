#region Purpose
// Compile-time warning reporting for unintercepted RunAsync and logger configuration (NuruGenerator
// partial).
#endregion

#region Design
// - NURU_I001 skips a RunAsync call in the same EntryPointScope as a generator error, because that error is
//   why its app has no interceptor. A call elsewhere is still reported even when another app failed.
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
  private static void ReportRunAsyncNotIntercepted
  (
    SourceProductionContext ctx,
    ImmutableArray<RunAsyncCall> calls,
    GeneratorModelWithDiagnostics? modelWithDiags
  )
  {
    if (calls.IsEmpty)
      return;

    HashSet<Location> errorScopes = [];
    foreach (Diagnostic diagnostic in modelWithDiags?.Diagnostics ?? [])
    {
      if (diagnostic.Severity != DiagnosticSeverity.Error || diagnostic.Location.SourceTree is not SyntaxTree tree)
        continue;

      RoslynSyntaxNode node = tree.GetRoot(ctx.CancellationToken).FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
      errorScopes.Add(RunAsyncLocator.EntryPointScope(node).GetLocation());
    }

    HashSet<InterceptSiteModel> interceptedSites = [];
    if (modelWithDiags?.Model is { } model)
    {
      foreach (AppModel app in model.Apps)
      {
        if (app.InterceptSitesByMethod.TryGetSites("RunAsync", out EquatableArray<InterceptSiteModel> sites))
          interceptedSites.UnionWith(sites);
      }
    }

    foreach (RunAsyncCall call in calls)
    {
      if (call.Site is not null && interceptedSites.Contains(call.Site))
        continue;

      if (errorScopes.Contains(call.Scope))
        continue;

      ctx.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.RunAsyncNotIntercepted,
        call.Location,
        call.ReceiverText));
    }
  }

  private static void ReportLoggerWithoutConfigurationWarnings(SourceProductionContext ctx, GeneratorModel model)
  {
    bool hasLoggingConfigured = model.Apps.Any(a =>
      a.HasLogging || (a.HasTelemetry && (a.TelemetryOptions?.EnableLogging ?? true)));
    if (hasLoggingConfigured)
      return;

    IEnumerable<string> loggerSiteTypes = model.AllBehaviors
      .SelectMany(behavior => behavior.ConstructorDependencies)
      .Concat(model.AllRoutes.SelectMany(route =>
        route.Handler.ServiceParameters.Concat(route.Handler.ConstructorDependencies)))
      .Select(dep => dep.ParameterTypeName)
      .Concat(model.AllServices.SelectMany(service =>
        service.ConstructorParameters.Select(parameter => parameter.TypeName)
          .Concat(service.ConstructorDependencyTypes)));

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

      ctx.ReportDiagnostic(Diagnostic.Create(
        DiagnosticDescriptors.LoggerInjectedWithoutConfiguration,
        Location.None,
        category));
    }
  }
}
