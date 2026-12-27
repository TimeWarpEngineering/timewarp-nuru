#region Purpose
// Validates service registrations for source-generated DI compatibility (NURU050-NURU056).
#endregion

#region Design
// All validation is skipped when UseMicrosoftDependencyInjection = true.
// - Always-available services need no registration: ITerminal, IConfiguration, IConfigurationRoot, NuruApp,
//   CancellationToken (a special parameter), the framework service types, and the mediator services when the
//   generated mediator is present (ISender, IPublisher, IMediator).
// - ILogger, ILogger<T> and ILoggerFactory are always resolvable (via NullLogger without logging), so
//   NURU_H007 warns instead of NURU050.
// - Only IOptions<T> is bound from configuration by ServiceResolverEmitter, for delegate parameters and
//   endpoint Handler constructors. An unregistered IOptionsSnapshot<T> or IOptionsMonitor<T> is reported as
//   NURU050 rather than compiled to null. Behavior constructors skip every options type.
// - Services registered through HttpClient are added to the registered set; names are stored both with and
//   without the `global::` prefix for matching.
// - Registration locations are keyed by the normalized full name (cycle detection) and by short name
//   (lifetime mismatches), so diagnostics anchor at the registration when it is known.
// - NURU051 requires registration only when the emitter has no constructor default to use. Registered
//   dependencies still participate in cycle and lifetime checks even when they have defaults.
// - NURU050 anchors at the route when its location is known; behavior constructor dependencies have no route
//   to anchor to.
// - Known-safe extension methods do not trigger NURU052; they register standard services that Nuru handles at
//   runtime.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static partial class ServiceValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    AppModel appModel,
    IReadOnlyDictionary<string, Location>? routeLocations = null,
    bool hasGeneratedMediator = false,
    Compilation? compilation = null)
  {
    if (appModel.UseMicrosoftDependencyInjection)
      return [];

    List<Diagnostic> diagnostics = [];

    HashSet<string> registeredServices = BuildRegisteredServiceSet(appModel.ServicesEquatableArray);

    if (hasGeneratedMediator)
      AddMediatorServices(registeredServices);

    if (!appModel.HttpClientConfigurationsEquatableArray.IsDefaultOrEmpty)
    {
      foreach (HttpClientConfiguration httpClientConfiguration in appModel.HttpClientConfigurationsEquatableArray)
      {
        if (httpClientConfiguration.ServiceTypeName is not null)
        {
          registeredServices.Add(httpClientConfiguration.ServiceTypeName);
          registeredServices.Add(NormalizeTypeName(httpClientConfiguration.ServiceTypeName));
        }
      }
    }

    Dictionary<string, Location> serviceLocationByImpl = [with(StringComparer.Ordinal)];
    Dictionary<string, Location> serviceLocationByShortImpl = [with(StringComparer.Ordinal)];
    if (!appModel.ServicesEquatableArray.IsDefaultOrEmpty)
    {
      foreach (ServiceDefinition serviceDefinition in appModel.ServicesEquatableArray)
      {
        Location? location = serviceDefinition.RegistrationLocationInfo?.ToLocation(compilation);
        if (location is null)
          continue;

        serviceLocationByImpl.TryAdd(NormalizeTypeName(serviceDefinition.ImplementationTypeName), location);
        serviceLocationByShortImpl.TryAdd(serviceDefinition.ShortImplementationTypeName, location);
      }
    }

    ValidateHandlerServiceRequirements(appModel, registeredServices, routeLocations, diagnostics);

    ValidateServiceConstructorDependencies(appModel.ServicesEquatableArray, registeredServices, diagnostics, compilation);

    ValidateUnsupportedRegistrations(appModel.ServicesEquatableArray, diagnostics, compilation);

    ValidateTypeAccessibility(appModel.ServicesEquatableArray, diagnostics, compilation);

    ValidateCircularDependencies(appModel.ServicesEquatableArray, serviceLocationByImpl, diagnostics);

    ValidateLifetimeMismatches(appModel.ServicesEquatableArray, serviceLocationByShortImpl, diagnostics);

    return [.. diagnostics];
  }

  private static readonly HashSet<string> WhitelistedExtensionMethods =
    [with(StringComparer.Ordinal), "AddLogging", "AddHttpClient"];

  public static ImmutableArray<Diagnostic> ValidateExtensionMethods(
    ImmutableArray<ExtensionMethodCall> extensionMethods,
    bool useMicrosoftDependencyInjection,
    Compilation? compilation = null)
  {
    if (useMicrosoftDependencyInjection || extensionMethods.IsDefaultOrEmpty)
      return [];

    return [.. extensionMethods
      .Where(extensionMethodCall => !WhitelistedExtensionMethods.Contains(extensionMethodCall.MethodName))
      .Select(extensionMethodCall => Diagnostic.Create(
        DiagnosticDescriptors.ExtensionMethodRegistrationDiagnosticDescriptor,
        extensionMethodCall.LocationInfo?.ToLocation(compilation) ?? Location.None,
        extensionMethodCall.MethodName))];
  }

  private static HashSet<string> BuildRegisteredServiceSet(ImmutableArray<ServiceDefinition> services)
  {
    HashSet<string> set = [with(StringComparer.Ordinal)];

    if (!services.IsDefaultOrEmpty)
    {
      foreach (ServiceDefinition serviceDefinition in services)
      {
        set.Add(serviceDefinition.ServiceTypeName);
        set.Add(NormalizeTypeName(serviceDefinition.ServiceTypeName));
      }
    }

    AddBuiltInServices(set);

    return set;
  }

  private static void AddBuiltInServices(HashSet<string> set)
  {
    set.Add("global::TimeWarp.Terminal.ITerminal");
    set.Add("TimeWarp.Terminal.ITerminal");
    set.Add("ITerminal");

    set.Add("global::Microsoft.Extensions.Configuration.IConfiguration");
    set.Add("Microsoft.Extensions.Configuration.IConfiguration");
    set.Add("IConfiguration");

    set.Add("global::Microsoft.Extensions.Configuration.IConfigurationRoot");
    set.Add("Microsoft.Extensions.Configuration.IConfigurationRoot");
    set.Add("IConfigurationRoot");

    set.Add("global::TimeWarp.Nuru.NuruApp");
    set.Add("TimeWarp.Nuru.NuruApp");
    set.Add("NuruApp");

    set.Add("global::System.Threading.CancellationToken");
    set.Add("System.Threading.CancellationToken");
    set.Add("CancellationToken");
  }

  private static void AddMediatorServices(HashSet<string> set)
  {
    foreach (string name in (string[])["ISender", "IPublisher", "IMediator"])
    {
      set.Add($"global::TimeWarp.Mediator.{name}");
      set.Add($"TimeWarp.Mediator.{name}");
    }
  }

  private static void ValidateHandlerServiceRequirements(
    AppModel appModel,
    HashSet<string> registeredServices,
    IReadOnlyDictionary<string, Location>? routeLocations,
    List<Diagnostic> diagnostics)
  {
    if (appModel.RoutesEquatableArray.IsDefaultOrEmpty)
      return;

    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      Location routeLocation = routeLocations is not null
        ? RouteLocationLookup.FindOrNone(routeDefinition, routeLocations)
        : Location.None;

      foreach (ParameterBinding parameterBinding in routeDefinition.HandlerDefinition.ServiceParameters)
      {
        ValidateServiceRequirement(parameterBinding.ParameterTypeName, registeredServices, routeLocation, diagnostics, onlyBoundOptionsResolve: true);
      }

      if (!routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ParameterBinding dependencyParameterBinding in routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray)
        {
          ValidateServiceRequirement(dependencyParameterBinding.ParameterTypeName, registeredServices, routeLocation, diagnostics, onlyBoundOptionsResolve: true);
        }
      }
    }

    if (!appModel.BehaviorsEquatableArray.IsDefaultOrEmpty)
    {
      foreach (BehaviorDefinition behaviorDefinition in appModel.BehaviorsEquatableArray)
      {
        if (!behaviorDefinition.ConstructorDependenciesEquatableArray.IsDefaultOrEmpty)
        {
          foreach (ParameterBinding dependencyParameterBinding in behaviorDefinition.ConstructorDependenciesEquatableArray)
          {
            ValidateServiceRequirement(dependencyParameterBinding.ParameterTypeName, registeredServices, Location.None, diagnostics);
          }
        }
      }
    }
  }

  private static void ValidateServiceRequirement(
    string? typeName,
    HashSet<string> registeredServices,
    Location location,
    List<Diagnostic> diagnostics,
    bool onlyBoundOptionsResolve = false)
  {
    if (typeName is null)
      return;

    if (onlyBoundOptionsResolve ? IsBoundOptionsType(typeName) : IsOptionsType(typeName))
      return;

    if (LoggerExpressions.IsLoggingServiceType(typeName))
      return;

    if (!IsServiceRegistered(typeName, registeredServices))
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.UnregisteredServiceDiagnosticDescriptor,
        location,
        GetShortTypeName(typeName)));
    }
  }

  private static void ValidateServiceConstructorDependencies(
    ImmutableArray<ServiceDefinition> services,
    HashSet<string> registeredServices,
    List<Diagnostic> diagnostics,
    Compilation? compilation)
  {
    if (services.IsDefaultOrEmpty)
      return;

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (!serviceDefinition.HasConstructorDependencies)
        continue;

      List<string> missingDeps = [];
      IEnumerable<string> requiredTypes = serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty
        ? serviceDefinition.ConstructorDependencyTypesEquatableArray
        : serviceDefinition.ConstructorParametersEquatableArray
          .Where(static constructorParameter => !constructorParameter.HasDefaultValue || constructorParameter.DefaultValue is null)
          .Select(static constructorParameter => constructorParameter.TypeName);

      foreach (string depType in requiredTypes)
      {
        if (!IsServiceRegistered(depType, registeredServices))
        {
          if (FrameworkServices.IsFrameworkServiceType(depType))
            continue;

          if (LoggerExpressions.IsLoggingServiceType(depType))
            continue;

          if (IsOptionsType(depType))
            continue;

          missingDeps.Add(GetShortTypeName(depType));
        }
      }

      if (missingDeps.Count > 0)
      {
        Location location = serviceDefinition.RegistrationLocationInfo?.ToLocation(compilation) ?? Location.None;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.ServiceHasConstructorDependenciesDiagnosticDescriptor,
          location,
          GetShortTypeName(serviceDefinition.ImplementationTypeName),
          string.Join(", ", missingDeps)));
      }
    }
  }

  private static void ValidateUnsupportedRegistrations(
    ImmutableArray<ServiceDefinition> services,
    List<Diagnostic> diagnostics,
    Compilation? compilation)
  {
    if (services.IsDefaultOrEmpty)
      return;

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.ServiceRegistrationKind == ServiceRegistrationKind.Type)
        continue;

      Location location = serviceDefinition.RegistrationLocationInfo?.ToLocation(compilation) ?? Location.None;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.FactoryDelegateNotSupportedDiagnosticDescriptor,
        location,
        GetShortTypeName(serviceDefinition.ServiceTypeName),
        serviceDefinition.ServiceRegistrationKind == ServiceRegistrationKind.Instance ? "instance" : "factory delegate"));
    }
  }

  private static void ValidateTypeAccessibility(
    ImmutableArray<ServiceDefinition> services,
    List<Diagnostic> diagnostics,
    Compilation? compilation)
  {
    if (services.IsDefaultOrEmpty)
      return;

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (!serviceDefinition.IsInternalType)
        continue;

      Location location = serviceDefinition.RegistrationLocationInfo?.ToLocation(compilation) ?? Location.None;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InternalTypeNotAccessibleDiagnosticDescriptor,
        location,
        GetShortTypeName(serviceDefinition.ImplementationTypeName)));
    }
  }

  private static void ValidateCircularDependencies(
    ImmutableArray<ServiceDefinition> services,
    Dictionary<string, Location> serviceLocationByImpl,
    List<Diagnostic> diagnostics)
  {
    if (services.IsDefaultOrEmpty)
      return;

    ImmutableArray<string> cycles = DependencyGraphBuilder.DetectCircularDependencies(services);

    if (!cycles.IsDefaultOrEmpty && cycles.Length > 0)
    {
      Location location = Location.None;
      foreach (string node in cycles)
      {
        if (serviceLocationByImpl.TryGetValue(NormalizeTypeName(node), out Location? foundLocation))
        {
          location = foundLocation;
          break;
        }
      }

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.CircularDependencyDiagnosticDescriptor,
        location,
        string.Join(" -> ", cycles)));
    }
  }

  private static void ValidateLifetimeMismatches(
    ImmutableArray<ServiceDefinition> services,
    Dictionary<string, Location> serviceLocationByShortImpl,
    List<Diagnostic> diagnostics)
  {
    if (services.IsDefaultOrEmpty)
      return;

    ImmutableArray<(string DependentService, string DependencyService, string DependentLifetime, string DependencyLifetime)> mismatches =
      DependencyGraphBuilder.DetectLifetimeMismatches(services);

    if (!mismatches.IsDefaultOrEmpty)
    {
      foreach ((string dependentService, string dependencyService, string dependentLifetime, string dependencyLifetime) in mismatches)
      {
        Location location = serviceLocationByShortImpl.TryGetValue(dependentService, out Location? foundLocation)
          ? foundLocation
          : Location.None;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.LifetimeMismatchDiagnosticDescriptor,
          location,
          dependentService,
          dependentLifetime,
          dependencyService,
          dependencyLifetime));
      }
    }
  }
}
