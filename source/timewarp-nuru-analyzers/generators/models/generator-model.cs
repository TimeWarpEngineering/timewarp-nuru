#region Purpose
// Top-level model handed to the emitter: all apps plus shared metadata, with per-app interceptors.
#endregion

#region Design
// - `EndpointsEquatableArray` are routes from `[NuruRoute]` classes and are shared across all apps.
// - `GeneratedMediatorNamespace` is where TimeWarp.Mediator emits `AddGeneratedMediator()`; null means no
//   generated mediator.
// - `ProblemRendererTypeName` is the one visible `IResponseRenderer<SharedProblemDetails>`, or null; it
//   renders bind failures and escaped exceptions when no registered service provides a renderer.
// - `SourceGenDIRequiresMediator` is true when a source-gen DI app injects `ISender`, `IPublisher` or
//   `IMediator`, or has a command route that dispatches through the mediator. A nested handler skips the
//   mediator when the app uses direct invoke or the compilation has no generated mediator; every other
//   command endpoint still needs `__GetMediator()`.
// - `AllBehaviors`, `AllServices` and `AllConverters` are deduplicated by type name across apps.
// - `Name`, `Description`, `AiPrompt`, `OptionsHelpModel` and `OptionsReplModel` come from the first app that defines them.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record GeneratorModel(
  EquatableArray<AppModel> AppsEquatableArray,
  EquatableArray<string> UserUsingsEquatableArray,
  EquatableArray<RouteDefinition> EndpointsEquatableArray,
  string? Version,
  string? CommitHash,
  string? CommitDate,
  string? GeneratedMediatorNamespace = null,
  string? ProblemRendererTypeName = null)
{
  public bool HasGeneratedMediator => GeneratedMediatorNamespace is not null;

  public bool HasHelp => AppsEquatableArray.Any(a => a.HasHelp);

  public bool HasRepl => AppsEquatableArray.Any(a => a.HasRepl);

  public bool HasConfiguration => AppsEquatableArray.Any(a => a.HasConfiguration);

  public bool HasCheckUpdatesRoute => AppsEquatableArray.Any(a => a.HasCheckUpdatesRoute);

  public bool HasTelemetry => AppsEquatableArray.Any(a => a.HasTelemetry);

  public bool UsesMicrosoftDependencyInjection => AppsEquatableArray.Any(a => a.UseMicrosoftDependencyInjection);

  public bool SourceGenDIRequiresMediator
  {
    get
    {
      AppModel[] sourceGenApps = [.. AppsEquatableArray.Where(a => !a.UseMicrosoftDependencyInjection)];
      if (sourceGenApps.Length == 0)
        return false;

      IEnumerable<string> handlerTypes = sourceGenApps
        .SelectMany(a => a.RoutesEquatableArray)
        .Concat(EndpointsEquatableArray)
        .SelectMany(r => r.HandlerDefinition.ServiceParameters.Concat(r.HandlerDefinition.ConstructorDependenciesEquatableArray))
        .Select(p => p.ParameterTypeName);

      IEnumerable<string> serviceTypes = sourceGenApps
        .SelectMany(a => a.ServicesEquatableArray)
        .SelectMany(s => s.ConstructorParametersEquatableArray.Select(p => p.TypeName).Concat(s.ConstructorDependencyTypesEquatableArray));

      IEnumerable<string> behaviorTypes = sourceGenApps
        .SelectMany(a => a.BehaviorsEquatableArray)
        .SelectMany(b => b.ConstructorDependenciesEquatableArray)
        .Select(p => p.ParameterTypeName);

      if (handlerTypes.Concat(serviceTypes).Concat(behaviorTypes).Any(FrameworkServices.IsMediatorServiceType))
        return true;

      foreach (AppModel appModel in sourceGenApps)
      {
        foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray.Concat(EndpointsEquatableArray))
        {
          if (RouteDispatchesThroughMediator(routeDefinition, appModel.UseDirectInvoke))
            return true;
        }
      }

      return false;
    }
  }

  private bool RouteDispatchesThroughMediator(RouteDefinition routeDefinition, bool useDirectInvoke)
  {
    if (routeDefinition.HandlerDefinition.HandlerKind != HandlerKind.Command)
      return false;

    if (routeDefinition.HandlerDefinition.NestedHandlerTypeName is not null
        && (useDirectInvoke || !HasGeneratedMediator))
    {
      return false;
    }

    return true;
  }

  public IEnumerable<BehaviorDefinition> AllBehaviors =>
    AppsEquatableArray.SelectMany(a => a.BehaviorsEquatableArray).DistinctBy(b => b.FullTypeName);

  public IEnumerable<ServiceDefinition> AllServices =>
    AppsEquatableArray.SelectMany(a => a.ServicesEquatableArray).DistinctBy(s => s.ImplementationTypeName);

  public IEnumerable<CustomConverterDefinition> AllConverters =>
    AppsEquatableArray.SelectMany(a => a.CustomConvertersEquatableArray).DistinctBy(c => c.ConverterTypeName);

  public string? Name => AppsEquatableArray.FirstOrDefault(a => a.Name is not null)?.Name;

  public string? Description => AppsEquatableArray.FirstOrDefault(a => a.Description is not null)?.Description;

  public string? AiPrompt => AppsEquatableArray.FirstOrDefault(a => a.AiPrompt is not null)?.AiPrompt;

  public HelpModel? OptionsHelpModel => AppsEquatableArray.FirstOrDefault(a => a.OptionsHelpModel is not null)?.OptionsHelpModel;

  public ReplModel? OptionsReplModel => AppsEquatableArray.FirstOrDefault(a => a.OptionsReplModel is not null)?.OptionsReplModel;

  public IEnumerable<RouteDefinition> AllRoutes =>
    AppsEquatableArray.SelectMany(a => a.RoutesEquatableArray).Concat(EndpointsEquatableArray);
}
