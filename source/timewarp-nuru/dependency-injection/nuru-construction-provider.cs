#region Purpose
// Marks session-scoped services so command construction resolves them from the root provider.
#endregion

#region Design
// - NuruSessionServiceType marks a service registered with AddSessionScoped so command construction
//   resolves it from the root provider; a REPL command scope must not dispose it.
// - The construction provider forwards marked types to the root and everything else to the command
//   provider. The marker set is built lazily on first resolution.
#endregion

namespace TimeWarp.Nuru;

internal sealed class NuruSessionServiceType
{
  public NuruSessionServiceType(Type serviceType)
  {
    ArgumentNullException.ThrowIfNull(serviceType);
    ServiceType = serviceType;
  }

  public Type ServiceType { get; }
}

internal sealed class NuruConstructionProvider : IServiceProvider
{
  private readonly IServiceProvider RootServiceProvider;
  private readonly IServiceProvider InnerServiceProvider;
  private HashSet<Type>? SessionTypes;

  public NuruConstructionProvider(IServiceProvider rootServiceProvider, IServiceProvider innerServiceProvider)
  {
    ArgumentNullException.ThrowIfNull(rootServiceProvider);
    ArgumentNullException.ThrowIfNull(innerServiceProvider);
    RootServiceProvider = rootServiceProvider;
    InnerServiceProvider = innerServiceProvider;
  }

  public object? GetService(Type serviceType)
  {
    ArgumentNullException.ThrowIfNull(serviceType);

    SessionTypes ??=
    [
      .. RootServiceProvider.GetServices<NuruSessionServiceType>().Select(static nuruSessionServiceType => nuruSessionServiceType.ServiceType)
    ];

    if (SessionTypes.Contains(serviceType))
      return RootServiceProvider.GetService(serviceType);

    return InnerServiceProvider.GetService(serviceType);
  }
}
