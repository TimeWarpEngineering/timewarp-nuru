#region Purpose
// Validates service registrations for source-generated DI compatibility (NURU050-NURU056).
#endregion

#region Design
// All validation is skipped when UseMicrosoftDependencyInjection = true.
// - ServiceResolver checks each required dependency without expanding transient graphs. Validation
//   reports missing registrations before emission, including typed clients without an implementation.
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

    ServiceResolver serviceResolver = new(appModel.ServicesEquatableArray, appModel.HttpClientConfigurationsEquatableArray,
      hasGeneratedMediator: hasGeneratedMediator);

    Dictionary<string, Location> serviceLocationByImpl = [with(StringComparer.Ordinal)];
    Dictionary<string, Location> serviceLocationByShortImpl = [with(StringComparer.Ordinal)];
    if (!appModel.ServicesEquatableArray.IsDefaultOrEmpty)
    {
      foreach (ServiceDefinition serviceDefinition in appModel.ServicesEquatableArray)
      {
        Location? location = serviceDefinition.RegistrationLocationInfo?.ToLocation(compilation);
        if (location is null)
          continue;

        serviceLocationByImpl.TryAdd(CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ImplementationTypeName), location);
        serviceLocationByShortImpl.TryAdd(serviceDefinition.ShortImplementationTypeName, location);
      }
    }

    ValidateHandlerServiceRequirements(appModel, serviceResolver, routeLocations, diagnostics);

    ValidateServiceConstructorDependencies(appModel.ServicesEquatableArray, serviceResolver, diagnostics, compilation);

    ValidateUnsupportedRegistrations(appModel.ServicesEquatableArray, diagnostics, compilation);

    ValidateTypeAccessibility(appModel.ServicesEquatableArray, diagnostics, compilation);

    ValidateCircularDependencies(appModel.ServicesEquatableArray, serviceLocationByImpl, diagnostics);

    ValidateLifetimeMismatches(appModel.ServicesEquatableArray, serviceLocationByShortImpl, diagnostics);

    return [.. diagnostics];
  }

  private static readonly HashSet<string> WhitelistedExtensionMethods =
    [with(StringComparer.Ordinal), "AddLogging"];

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

  private static void ValidateHandlerServiceRequirements(
    AppModel appModel,
    ServiceResolver serviceResolver,
    IReadOnlyDictionary<string, Location>? routeLocations,
    List<Diagnostic> diagnostics)
  {
    foreach (RouteDefinition routeDefinition in appModel.RoutesEquatableArray)
    {
      Location routeLocation = routeLocations is not null
        ? RouteLocationLookup.FindOrNone(routeDefinition, routeLocations)
        : Location.None;

      foreach (ParameterBinding parameterBinding in routeDefinition.HandlerDefinition.ServiceParameters)
      {
        ValidateServiceRequirement(parameterBinding.ParameterTypeName, serviceResolver, ServiceSite.Delegate, routeLocation, diagnostics);
      }

      if (!routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ParameterBinding dependencyParameterBinding in routeDefinition.HandlerDefinition.ConstructorDependenciesEquatableArray)
        {
          ValidateServiceRequirement(dependencyParameterBinding.ParameterTypeName, serviceResolver, ServiceSite.Handler, routeLocation, diagnostics);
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
            ValidateServiceRequirement(dependencyParameterBinding.ParameterTypeName, serviceResolver, ServiceSite.Behavior, Location.None, diagnostics);
          }
        }
      }
    }
  }

  private static void ValidateServiceRequirement(
    string typeName,
    ServiceResolver serviceResolver,
    ServiceSite serviceSite,
    Location location,
    List<Diagnostic> diagnostics)
  {
    ServiceResolveMode serviceResolveMode = serviceSite == ServiceSite.Behavior ? ServiceResolveMode.ProcessInit : ServiceResolveMode.Command;
    if (!serviceResolver.Resolve(typeName, serviceResolveMode, serviceSite).IsRegistered)
    {
      diagnostics.Add(Diagnostic.Create(
        DiagnosticDescriptors.UnregisteredServiceDiagnosticDescriptor,
        location,
        GetShortTypeName(typeName)));
    }
  }

  private static void ValidateServiceConstructorDependencies(
    ImmutableArray<ServiceDefinition> services,
    ServiceResolver serviceResolver,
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
      IEnumerable<string> requiredTypes = serviceDefinition.ConstructorParametersEquatableArray
        .Where(static constructorParameter => !constructorParameter.HasDefaultValue || constructorParameter.DefaultValue is null)
        .Select(static constructorParameter => constructorParameter.TypeName);

      foreach (string depType in requiredTypes)
      {
        if (!serviceResolver.Resolve(depType, ServiceResolveMode.ProcessInit, ServiceSite.Constructor).IsRegistered)
          missingDeps.Add(GetShortTypeName(depType));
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
        if (serviceLocationByImpl.TryGetValue(CSharpIdentifierUtils.WithoutGlobalPrefix(node), out Location? foundLocation))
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
