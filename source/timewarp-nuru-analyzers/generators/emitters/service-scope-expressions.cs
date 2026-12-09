#region Purpose
// Expressions that read or construct a source-generated service for its lifetime.
#endregion

#region Design
// A read calls the field's __Resolve accessor, which builds the instance on first use.
// Command resolution reads the REPL ternary for Scoped. A Scoped service that injects a session or
// command service always reads the run's command slot, and a process-lifetime constructor builds
// its own copy of a per-run service instead of keeping the run's.
// - A process-lifetime constructor (a singleton, reported by NURU056) must not keep the run's instance,
//   because the run disposes it; it builds its own copy.
// - A Scoped service that injects a session or command service lives in the run's command slot.
#endregion

namespace TimeWarp.Nuru.Generators;

internal enum ServiceResolveMode
{
  ProcessInit,

  Command,

  Session
}

internal static class ServiceScopeExpressions
{
  internal static string SessionField(string implementationTypeName) =>
    "__ses_" + Sanitize(implementationTypeName);

  internal static string CommandField(string implementationTypeName) =>
    "__cmd_" + Sanitize(implementationTypeName);

  internal static string ResolverName(string fieldName) => "__Resolve" + fieldName;

  internal static bool IsPerRun(ServiceDefinition serviceDefinition, ImmutableArray<ServiceDefinition> services) =>
    serviceDefinition.ServiceLifetime is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped ||
    (serviceDefinition.ServiceLifetime == ServiceLifetime.Scoped && DependencyGraphBuilder.DependsOnInvocationScope(serviceDefinition, services));

  internal static string Read
  (
    ServiceDefinition serviceDefinition,
    ImmutableArray<ServiceDefinition> services,
    ServiceResolveMode serviceResolveMode
  )
  {
    if (serviceResolveMode == ServiceResolveMode.ProcessInit && IsPerRun(serviceDefinition, services))
      return Construct(serviceDefinition, services, serviceResolveMode);

    string implementationTypeName = serviceDefinition.ImplementationTypeName;
    string processRead = ResolveCall(InterceptorEmitter.GetServiceFieldName(implementationTypeName));
    return serviceDefinition.ServiceLifetime switch
    {
      ServiceLifetime.Singleton => processRead,
      ServiceLifetime.SessionScoped => ResolveCall(SessionField(implementationTypeName)),
      ServiceLifetime.CommandScoped => ResolveCall(CommandField(implementationTypeName)),
      ServiceLifetime.Scoped when IsPerRun(serviceDefinition, services) => ResolveCall(CommandField(implementationTypeName)),
      ServiceLifetime.Scoped => serviceResolveMode == ServiceResolveMode.Command
        ? $"(__replCommandActive ? {ResolveCall(CommandField(implementationTypeName))} : {processRead})"
        : processRead,
      _ => throw new InvalidOperationException($"Service lifetime {serviceDefinition.ServiceLifetime} is constructed, not read.")
    };
  }

  internal static string Construct
  (
    ServiceDefinition serviceDefinition,
    ImmutableArray<ServiceDefinition> services,
    ServiceResolveMode serviceResolveMode
  )
  {
    string args = ServiceResolverEmitter.ResolveConstructorArguments(serviceDefinition, services, serviceResolveMode);
    string created = args.Length == 0
      ? $"new {serviceDefinition.ImplementationTypeName}()"
      : $"new {serviceDefinition.ImplementationTypeName}({args})";

    string track = TrackMethod(serviceResolveMode);
    return track.Length == 0 ? created : $"{track}({created})";
  }

  internal static string TrackMethod(ServiceResolveMode serviceResolveMode) => serviceResolveMode switch
  {
    ServiceResolveMode.Command => "__TrackCommand",
    ServiceResolveMode.Session => "__TrackSession",
    _ => ""
  };

  private static string ResolveCall(string fieldName) => ResolverName(fieldName) + "()";

  private static string Sanitize(string implementationTypeName)
  {
    string name = implementationTypeName;
    if (name.StartsWith("global::", StringComparison.Ordinal))
      name = name[8..];

    return name.Replace(".", "_", StringComparison.Ordinal);
  }
}
