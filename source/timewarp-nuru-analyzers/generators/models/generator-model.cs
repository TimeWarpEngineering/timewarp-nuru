#region Purpose
// Top-level model handed to the emitter: all apps plus shared metadata, with per-app interceptors.
#endregion

#region Design
// - `Endpoints` are routes from `[NuruRoute]` classes and are shared across all apps.
// - `GeneratedMediatorNamespace` is where TimeWarp.Mediator emits `AddGeneratedMediator()`; null means no
//   generated mediator.
// - `ProblemRendererTypeName` is the one visible `IResponseRenderer<SharedProblemDetails>`, or null; it
//   renders bind failures and escaped exceptions when no registered service provides a renderer.
// - `SourceGenDIRequiresMediator` is true when a source-gen DI app injects `ISender`, `IPublisher` or
//   `IMediator`, or has a command route that dispatches through the mediator. A nested handler skips the
//   mediator when the app uses direct invoke or the compilation has no generated mediator; every other
//   command endpoint still needs `__GetMediator()`.
// - `AllBehaviors`, `AllServices` and `AllConverters` are deduplicated by type name across apps.
// - `Name`, `Description`, `AiPrompt`, `HelpOptions` and `ReplOptions` come from the first app that defines them.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record GeneratorModel(
  EquatableArray<AppModel> Apps,
  EquatableArray<string> UserUsings,
  EquatableArray<RouteDefinition> Endpoints,
  string? Version,
  string? CommitHash,
  string? CommitDate,
  string? GeneratedMediatorNamespace = null,
  string? ProblemRendererTypeName = null)
{
  public bool HasGeneratedMediator => GeneratedMediatorNamespace is not null;

  public bool HasHelp => Apps.Any(a => a.HasHelp);

  public bool HasRepl => Apps.Any(a => a.HasRepl);

  public bool HasConfiguration => Apps.Any(a => a.HasConfiguration);

  public bool HasCheckUpdatesRoute => Apps.Any(a => a.HasCheckUpdatesRoute);

  public bool HasTelemetry => Apps.Any(a => a.HasTelemetry);

  public bool UsesMicrosoftDependencyInjection => Apps.Any(a => a.UseMicrosoftDependencyInjection);

  public bool SourceGenDIRequiresMediator
  {
    get
    {
      AppModel[] sourceGenApps = [.. Apps.Where(a => !a.UseMicrosoftDependencyInjection)];
      if (sourceGenApps.Length == 0)
        return false;

      IEnumerable<string> handlerTypes = sourceGenApps
        .SelectMany(a => a.Routes)
        .Concat(Endpoints)
        .SelectMany(r => r.Handler.ServiceParameters.Concat(r.Handler.ConstructorDependencies))
        .Select(p => p.ParameterTypeName);

      IEnumerable<string> serviceTypes = sourceGenApps
        .SelectMany(a => a.Services)
        .SelectMany(s => s.ConstructorParameters.Select(p => p.TypeName).Concat(s.ConstructorDependencyTypes));

      IEnumerable<string> behaviorTypes = sourceGenApps
        .SelectMany(a => a.Behaviors)
        .SelectMany(b => b.ConstructorDependencies)
        .Select(p => p.ParameterTypeName);

      if (handlerTypes.Concat(serviceTypes).Concat(behaviorTypes).Any(FrameworkServices.IsMediatorServiceType))
        return true;

      foreach (AppModel app in sourceGenApps)
      {
        foreach (RouteDefinition route in app.Routes.Concat(Endpoints))
        {
          if (RouteDispatchesThroughMediator(route, app.UseDirectInvoke))
            return true;
        }
      }

      return false;
    }
  }

  private bool RouteDispatchesThroughMediator(RouteDefinition route, bool useDirectInvoke)
  {
    if (route.Handler.HandlerKind != HandlerKind.Command)
      return false;

    if (route.Handler.NestedHandlerTypeName is not null
        && (useDirectInvoke || !HasGeneratedMediator))
    {
      return false;
    }

    return true;
  }

  public IEnumerable<BehaviorDefinition> AllBehaviors =>
    Apps.SelectMany(a => a.Behaviors).DistinctBy(b => b.FullTypeName);

  public IEnumerable<ServiceDefinition> AllServices =>
    Apps.SelectMany(a => a.Services).DistinctBy(s => s.ImplementationTypeName);

  public IEnumerable<CustomConverterDefinition> AllConverters =>
    Apps.SelectMany(a => a.CustomConverters).DistinctBy(c => c.ConverterTypeName);

  public string? Name => Apps.FirstOrDefault(a => a.Name is not null)?.Name;

  public string? Description => Apps.FirstOrDefault(a => a.Description is not null)?.Description;

  public string? AiPrompt => Apps.FirstOrDefault(a => a.AiPrompt is not null)?.AiPrompt;

  public HelpModel? HelpOptions => Apps.FirstOrDefault(a => a.HelpOptions is not null)?.HelpOptions;

  public ReplModel? ReplOptions => Apps.FirstOrDefault(a => a.ReplOptions is not null)?.ReplOptions;

  public IEnumerable<RouteDefinition> AllRoutes =>
    Apps.SelectMany(a => a.Routes).Concat(Endpoints);
}
