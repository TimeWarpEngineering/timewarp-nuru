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
// - NURU050 anchors at the route when its location is known; behavior constructor dependencies have no route
//   to anchor to.
// - Known-safe extension methods do not trigger NURU052; they register standard services that Nuru handles at
//   runtime.
#endregion

namespace TimeWarp.Nuru.Validation;

internal static partial class ServiceValidator
{
  public static ImmutableArray<Diagnostic> Validate(
    AppModel app,
    IReadOnlyDictionary<string, Location>? routeLocations = null,
    bool hasGeneratedMediator = false,
    Compilation? compilation = null)
  {
    if (app.UseMicrosoftDependencyInjection)
      return [];

    List<Diagnostic> diagnostics = [];

    HashSet<string> registeredServices = BuildRegisteredServiceSet(app.Services);

    if (hasGeneratedMediator)
      AddMediatorServices(registeredServices);

    if (!app.HttpClientConfigurations.IsDefaultOrEmpty)
    {
      foreach (HttpClientConfiguration httpConfig in app.HttpClientConfigurations)
      {
        if (httpConfig.ServiceTypeName is not null)
        {
          registeredServices.Add(httpConfig.ServiceTypeName);
          registeredServices.Add(NormalizeTypeName(httpConfig.ServiceTypeName));
        }
      }
    }

    Dictionary<string, Location> serviceLocationByImpl = [with(StringComparer.Ordinal)];
    Dictionary<string, Location> serviceLocationByShortImpl = [with(StringComparer.Ordinal)];
    if (!app.Services.IsDefaultOrEmpty)
    {
      foreach (ServiceDefinition service in app.Services)
      {
        Location? loc = service.RegistrationLocation?.ToLocation(compilation);
        if (loc is null)
          continue;

        serviceLocationByImpl.TryAdd(NormalizeTypeName(service.ImplementationTypeName), loc);
        serviceLocationByShortImpl.TryAdd(service.ShortImplementationTypeName, loc);
      }
    }

    ValidateHandlerServiceRequirements(app, registeredServices, routeLocations, diagnostics);

    ValidateServiceConstructorDependencies(app.Services, registeredServices, diagnostics, compilation);

    ValidateFactoryRegistrations(app.Services, diagnostics, compilation);

    ValidateTypeAccessibility(app.Services, diagnostics, compilation);

    ValidateCircularDependencies(app.Services, serviceLocationByImpl, diagnostics);

    ValidateLifetimeMismatches(app.Services, serviceLocationByShortImpl, diagnostics);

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
      .Where(ext => !WhitelistedExtensionMethods.Contains(ext.MethodName))
      .Select(ext => Diagnostic.Create(
        DiagnosticDescriptors.ExtensionMethodRegistration,
        ext.Location?.ToLocation(compilation) ?? Location.None,
        ext.MethodName))];
  }

  private static HashSet<string> BuildRegisteredServiceSet(ImmutableArray<ServiceDefinition> services)
  {
    HashSet<string> set = [with(StringComparer.Ordinal)];

    if (!services.IsDefaultOrEmpty)
    {
      foreach (ServiceDefinition service in services)
      {
        set.Add(service.ServiceTypeName);
        set.Add(NormalizeTypeName(service.ServiceTypeName));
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
    AppModel app,
    HashSet<string> registeredServices,
    IReadOnlyDictionary<string, Location>? routeLocations,
    List<Diagnostic> diagnostics)
  {
    if (app.Routes.IsDefaultOrEmpty)
      return;

    foreach (RouteDefinition route in app.Routes)
    {
      Location routeLocation = routeLocations is not null
        ? RouteLocationLookup.FindOrNone(route, routeLocations)
        : Location.None;

      foreach (ParameterBinding param in route.Handler.ServiceParameters)
      {
        ValidateServiceRequirement(param.ParameterTypeName, registeredServices, routeLocation, diagnostics, onlyBoundOptionsResolve: true);
      }

      if (!route.Handler.ConstructorDependencies.IsDefaultOrEmpty)
      {
        foreach (ParameterBinding dep in route.Handler.ConstructorDependencies)
        {
          ValidateServiceRequirement(dep.ParameterTypeName, registeredServices, routeLocation, diagnostics, onlyBoundOptionsResolve: true);
        }
      }
    }

    if (!app.Behaviors.IsDefaultOrEmpty)
    {
      foreach (BehaviorDefinition behavior in app.Behaviors)
      {
        if (!behavior.ConstructorDependencies.IsDefaultOrEmpty)
        {
          foreach (ParameterBinding dep in behavior.ConstructorDependencies)
          {
            ValidateServiceRequirement(dep.ParameterTypeName, registeredServices, Location.None, diagnostics);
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
        DiagnosticDescriptors.UnregisteredService,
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

    foreach (ServiceDefinition service in services)
    {
      if (!service.HasConstructorDependencies)
        continue;

      List<string> missingDeps = [];
      foreach (string depType in service.ConstructorDependencyTypes)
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
        Location location = service.RegistrationLocation?.ToLocation(compilation) ?? Location.None;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.ServiceHasConstructorDependencies,
          location,
          GetShortTypeName(service.ImplementationTypeName),
          string.Join(", ", missingDeps)));
      }
    }
  }

  private static void ValidateFactoryRegistrations(
    ImmutableArray<ServiceDefinition> services,
    List<Diagnostic> diagnostics,
    Compilation? compilation)
  {
    if (services.IsDefaultOrEmpty)
      return;

    foreach (ServiceDefinition service in services)
    {
      if (!service.IsFactoryRegistration)
        continue;

      Location location = service.RegistrationLocation?.ToLocation(compilation) ?? Location.None;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.FactoryDelegateNotSupported,
        location,
        GetShortTypeName(service.ServiceTypeName)));
    }
  }

  private static void ValidateTypeAccessibility(
    ImmutableArray<ServiceDefinition> services,
    List<Diagnostic> diagnostics,
    Compilation? compilation)
  {
    if (services.IsDefaultOrEmpty)
      return;

    foreach (ServiceDefinition service in services)
    {
      if (!service.IsInternalType)
        continue;

      Location location = service.RegistrationLocation?.ToLocation(compilation) ?? Location.None;

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.InternalTypeNotAccessible,
        location,
        GetShortTypeName(service.ImplementationTypeName)));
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
        if (serviceLocationByImpl.TryGetValue(NormalizeTypeName(node), out Location? loc))
        {
          location = loc;
          break;
        }
      }

      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.CircularDependency,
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
        Location location = serviceLocationByShortImpl.TryGetValue(dependentService, out Location? loc)
          ? loc
          : Location.None;

        diagnostics.Add(Diagnostic.Create(
          DiagnosticDescriptors.LifetimeMismatch,
          location,
          dependentService,
          dependentLifetime,
          dependencyService,
          dependencyLifetime));
      }
    }
  }
}
