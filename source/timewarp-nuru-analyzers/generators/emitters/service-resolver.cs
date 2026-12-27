#region Purpose
// Select the same service expression for validation and emission at each injection site.
#endregion
#region Design
// Validation inspects the result before cycle checks. Defer expression emission so a transient
// constructor graph is expanded only after the app has passed validation.
// Unsupported registrations count as present. Their own NURU053 or NURU054 stops emission.
// A runtime provider expression selects runtime DI. Behaviors use the app root, routes the active scope.
#endregion

namespace TimeWarp.Nuru.Generators;

internal enum ServiceSite
{
  Delegate,
  Handler,
  Behavior,
  Constructor
}

internal readonly struct ServiceResolution
{
  private readonly Func<string>? EmitExpression;

  private ServiceResolution(Func<string>? emit)
  {
    IsRegistered = true;
    EmitExpression = emit;
  }

  internal static ServiceResolution Expression(Func<string> emit) => new(emit);
  internal static ServiceResolution NotRegistered() => default;
  internal static ServiceResolution NotConstructible() => new(null);
  internal bool IsRegistered { get; }

  internal string Emit() => EmitExpression is not null
    ? EmitExpression()
    : throw new InvalidOperationException("An unresolved dependency reached emission after service validation.");
}

internal sealed class ServiceResolver(
  ImmutableArray<ServiceDefinition> services,
  ImmutableArray<HttpClientConfiguration> httpClients,
  string? runtimeProvider = null,
  string? loggerFactoryFieldName = null,
  bool hasGeneratedMediator = true)
{
  internal ServiceResolution Resolve(string typeName, ServiceResolveMode serviceResolveMode, ServiceSite serviceSite)
  {
    bool route = serviceSite is ServiceSite.Delegate or ServiceSite.Handler;
    if (ServiceResolverEmitter.IsConfigurationType(typeName))
      return ServiceResolution.Expression(() => route ? "configuration" : FrameworkServices.GetFieldRead(typeName));

    if (route)
    {
      string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(typeName);
      if (normalized is "TimeWarp.Terminal.ITerminal" or "ITerminal")
        return ServiceResolution.Expression(() => serviceSite == ServiceSite.Handler ? "app.Terminal" : "__fw_ITerminal");
      if (normalized is "TimeWarp.Nuru.NuruApp" or "NuruApp")
        return ServiceResolution.Expression(() => serviceSite == ServiceSite.Handler ? "app" : "__fw_NuruApp");
    }

    if ((route || runtimeProvider is not null) && LoggerExpressions.IsLoggingServiceType(typeName))
      return ServiceResolution.Expression(() => LoggerExpressions.Resolve(typeName, loggerFactoryFieldName));

    if (runtimeProvider is not null)
    {
      return ServiceResolution.Expression(() =>
        $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{typeName}>({runtimeProvider})");
    }

    if (FrameworkServices.IsFrameworkServiceType(typeName))
      return ServiceResolution.Expression(() => FrameworkServices.GetFieldRead(typeName));

    if (hasGeneratedMediator && FrameworkServices.IsMediatorServiceType(typeName))
      return ServiceResolution.Expression(static () => FrameworkServices.MediatorExpression);

    if (FindService(typeName, services) is ServiceDefinition serviceDefinition)
    {
      if (!serviceDefinition.CanConstruct)
        return ServiceResolution.NotConstructible();

      return ServiceResolution.Expression(() => serviceDefinition.ServiceLifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(serviceDefinition, this, serviceResolveMode)
        : ServiceScopeExpressions.Read(serviceDefinition, serviceResolveMode));
    }

    if (!httpClients.IsDefaultOrEmpty)
    {
      string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(typeName);
      foreach (HttpClientConfiguration httpClientConfiguration in httpClients)
      {
        if (httpClientConfiguration.ServiceTypeName is string serviceType
            && httpClientConfiguration.ImplementationTypeName is string implementation
            && CSharpIdentifierUtils.WithoutGlobalPrefix(serviceType) == normalized)
        {
          return ServiceResolution.Expression(() => $"new {implementation}({InterceptorEmitter.GetHttpClientFieldName(serviceType)})");
        }
      }
    }

    return ServiceResolution.NotRegistered();
  }

  internal static ServiceDefinition? FindService(string typeName, ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return null;

    string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(typeName);
    ServiceDefinition? matchedServiceDefinition = null;
    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.ServiceTypeName == typeName)
        return serviceDefinition;
      if (CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ServiceTypeName) == normalized)
        matchedServiceDefinition ??= serviceDefinition;
    }

    return matchedServiceDefinition;
  }
}
