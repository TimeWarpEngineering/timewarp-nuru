#region Purpose
// Expressions that read or construct a source-generated service for its lifetime.
#endregion

#region Design
// A read calls the field's __Resolve accessor, which builds the instance on first use.
// Scoped dependencies resolve against the active REPL or isolated call scope, or the process for CLI runs.
#endregion

namespace TimeWarp.Nuru.Generators;

internal enum ServiceResolveMode
{
  ProcessInit,

  Render,

  Command
}

internal static class ServiceScopeExpressions
{
  internal static string CommandField(string implementationTypeName) =>
    "__cmd_" + CSharpIdentifierUtils.TypeNameSuffix(implementationTypeName);

  internal static string ResolverName(string fieldName) => "__Resolve" + fieldName;

  internal static string Read
  (
    ServiceDefinition serviceDefinition,
    ServiceResolveMode serviceResolveMode
  )
  {
    string implementationTypeName = serviceDefinition.ImplementationTypeName;
    string processRead = ResolveCall(InterceptorEmitter.GetServiceFieldName(implementationTypeName));
    return serviceDefinition.ServiceLifetime switch
    {
      ServiceLifetime.Singleton => processRead,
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
    return $"{track}({created})";
  }

  internal static string TrackMethod(ServiceResolveMode serviceResolveMode) => serviceResolveMode switch
  {
    ServiceResolveMode.Command => "__TrackCommand",
    ServiceResolveMode.Render => "__renderScope.Own",
    _ => "__State.Own"
  };

  private static string ResolveCall(string fieldName) => ResolverName(fieldName) + "()";
}
