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

  public bool HasHelp => AppsEquatableArray.Any(appModel => appModel.HasHelp);

  public bool HasRepl => AppsEquatableArray.Any(appModel => appModel.HasRepl);

  public bool HasConfiguration => AppsEquatableArray.Any(appModel => appModel.HasConfiguration);

  public bool HasCheckUpdatesRoute => AppsEquatableArray.Any(appModel => appModel.HasCheckUpdatesRoute);

  public bool HasTelemetry => AppsEquatableArray.Any(appModel => appModel.HasTelemetry);

  public bool UsesMicrosoftDependencyInjection => AppsEquatableArray.Any(appModel => appModel.UseMicrosoftDependencyInjection);

  public bool SourceGenDIRequiresMediator
  {
    get
    {
      AppModel[] sourceGenApps = [.. AppsEquatableArray.Where(eachAppModel => !eachAppModel.UseMicrosoftDependencyInjection)];
      if (sourceGenApps.Length == 0)
        return false;

      IEnumerable<string> handlerTypes = sourceGenApps
        .SelectMany(eachAppModel => eachAppModel.RoutesEquatableArray)
        .Concat(EndpointsEquatableArray)
        .SelectMany(routeDefinition => routeDefinition.HandlerDefinition.ServiceParameters.Concat(routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray))
        .Select(parameterBinding => parameterBinding.ParameterTypeName);

      IEnumerable<string> serviceTypes = sourceGenApps
        .SelectMany(eachAppModel => eachAppModel.ServicesEquatableArray)
        .SelectMany(serviceDefinition => serviceDefinition.ConstructorParametersEquatableArray.Select(constructorParameter => constructorParameter.TypeName).Concat(serviceDefinition.ConstructorDependencyTypesEquatableArray));

      IEnumerable<string> behaviorTypes = sourceGenApps
        .SelectMany(eachAppModel => eachAppModel.BehaviorsEquatableArray)
        .SelectMany(behaviorDefinition => behaviorDefinition.ConstructorDependenciesEquatableArray)
        .Select(parameterBinding => parameterBinding.ParameterTypeName);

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
    AppsEquatableArray.SelectMany(appModel => appModel.BehaviorsEquatableArray).DistinctBy(behaviorDefinition => behaviorDefinition.FullTypeName);

  public IEnumerable<ServiceDefinition> AllServices =>
    AppsEquatableArray.SelectMany(appModel => appModel.ServicesEquatableArray).DistinctBy(serviceDefinition => serviceDefinition.ImplementationTypeName);

  public IEnumerable<CustomConverterDefinition> AllConverters =>
    AppsEquatableArray.SelectMany(appModel => appModel.CustomConvertersEquatableArray).DistinctBy(customConverterDefinition => customConverterDefinition.ConverterTypeName);

  public string? Name => AppsEquatableArray.FirstOrDefault(appModel => appModel.Name is not null)?.Name;

  public string? Description => AppsEquatableArray.FirstOrDefault(appModel => appModel.Description is not null)?.Description;

  public string? AiPrompt => AppsEquatableArray.FirstOrDefault(appModel => appModel.AiPrompt is not null)?.AiPrompt;

  public HelpModel? OptionsHelpModel => AppsEquatableArray.FirstOrDefault(appModel => appModel.OptionsHelpModel is not null)?.OptionsHelpModel;

  public ReplModel? OptionsReplModel => AppsEquatableArray.FirstOrDefault(appModel => appModel.OptionsReplModel is not null)?.OptionsReplModel;

  public IEnumerable<RouteDefinition> AllRoutes =>
    AppsEquatableArray.SelectMany(appModel => appModel.RoutesEquatableArray).Concat(EndpointsEquatableArray);
}
