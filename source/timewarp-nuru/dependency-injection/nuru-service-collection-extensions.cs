#region Purpose
// Extension methods that register session-scoped and command-scoped services.
#endregion

#region Design
// Both lifetimes register the service as a Microsoft DI transient whose factory delegates to
// NuruSessionCache or NuruCommandCache, so lifetime is enforced by the cache and not by
// IServiceScope.
// NuruGenerator recognizes AddSessionScoped, AddCommandScoped and the TryAdd forms by name in
// ConfigureServices and resolves them itself, so the generated resolver and the Microsoft
// provider path (UseMicrosoftDependencyInjection) honor the same lifetimes.
// Implementation types carry DynamicallyAccessedMembers(PublicConstructors) because activation
// uses ActivatorUtilities, which keeps the registrations trim and AOT friendly.
// - Session scope keeps one instance for a REPL session or one CLI invocation and disposes it when
//   that scope ends; command scope keeps one instance per command.
// - In the REPL AddScoped follows command scope. A single CLI run treats AddScoped as one instance for
//   the process, matching the source-generated resolver.
// - Session services also register a NuruSessionServiceType marker so command construction resolves
//   them from the root provider. Session factories receive the root provider; command factories
//   receive the command's provider.
// - The TryAdd forms skip registration when the service type is already registered.
#endregion

namespace TimeWarp.Nuru;

public static class NuruServiceCollectionExtensions
{
  public static IServiceCollection AddSessionScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    return AddSessionCached<TService>
    (
      serviceCollection,
      static serviceProvider => ActivatorUtilities.CreateInstance<TImplementation>(serviceProvider)
    );
  }

  public static IServiceCollection AddSessionScoped<TService>
  (
    this IServiceCollection serviceCollection,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddSessionCached(serviceCollection, implementationFactory);
  }

  public static IServiceCollection AddSessionScoped<TService, TImplementation>
  (
    this IServiceCollection serviceCollection,
    Func<IServiceProvider, TImplementation> implementationFactory
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddSessionCached<TService>(serviceCollection, implementationFactory);
  }

  public static IServiceCollection AddSessionScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    return AddSessionScoped<TService, TService>(serviceCollection);
  }

  public static IServiceCollection AddSessionScoped
  (
    this IServiceCollection serviceCollection,
    Type serviceType,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationType);
    serviceCollection.TryAddSingleton<NuruSessionCache>();
    serviceCollection.AddSingleton(new NuruSessionServiceType(serviceType));
    ObjectFactory objectFactory = ActivatorUtilities.CreateFactory(implementationType, Type.EmptyTypes);
    serviceCollection.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruSessionCache nuruSessionCache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return nuruSessionCache.GetOrCreate(serviceType, () => objectFactory(nuruSessionCache.RootServiceProvider, null)!);
      }
    );
    return serviceCollection;
  }

  public static IServiceCollection AddSessionScoped
  (
    this IServiceCollection serviceCollection,
    Type serviceType,
    Func<IServiceProvider, object> implementationFactory
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    serviceCollection.TryAddSingleton<NuruSessionCache>();
    serviceCollection.AddSingleton(new NuruSessionServiceType(serviceType));
    serviceCollection.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruSessionCache nuruSessionCache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return nuruSessionCache.GetOrCreate(serviceType, () => implementationFactory(nuruSessionCache.RootServiceProvider));
      }
    );
    return serviceCollection;
  }

  public static IServiceCollection AddSessionScoped<TService>
  (
    this IServiceCollection serviceCollection,
    TService implementationInstance
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(implementationInstance);
    return AddSessionCached<TService>(serviceCollection, _ => implementationInstance);
  }

  public static IServiceCollection AddCommandScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    return AddCommandCached<TService>
    (
      serviceCollection,
      static serviceProvider => ActivatorUtilities.CreateInstance<TImplementation>(serviceProvider)
    );
  }

  public static IServiceCollection AddCommandScoped<TService>
  (
    this IServiceCollection serviceCollection,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddCommandCached(serviceCollection, implementationFactory);
  }

  public static IServiceCollection AddCommandScoped<TService, TImplementation>
  (
    this IServiceCollection serviceCollection,
    Func<IServiceProvider, TImplementation> implementationFactory
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddCommandCached<TService>(serviceCollection, implementationFactory);
  }

  public static IServiceCollection AddCommandScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    return AddCommandScoped<TService, TService>(serviceCollection);
  }

  public static IServiceCollection AddCommandScoped
  (
    this IServiceCollection serviceCollection,
    Type serviceType,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationType);
    serviceCollection.TryAddSingleton<NuruCommandCache>();
    ObjectFactory objectFactory = ActivatorUtilities.CreateFactory(implementationType, Type.EmptyTypes);
    serviceCollection.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruCommandCache nuruCommandCache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return nuruCommandCache.GetOrCreate(serviceType, serviceProvider, eachServiceProvider => objectFactory(eachServiceProvider, null)!);
      }
    );
    return serviceCollection;
  }

  public static IServiceCollection AddCommandScoped
  (
    this IServiceCollection serviceCollection,
    Type serviceType,
    Func<IServiceProvider, object> implementationFactory
  )
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    serviceCollection.TryAddSingleton<NuruCommandCache>();
    serviceCollection.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruCommandCache nuruCommandCache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return nuruCommandCache.GetOrCreate(serviceType, serviceProvider, implementationFactory);
      }
    );
    return serviceCollection;
  }

  public static void TryAddSessionScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    if (serviceCollection.Any(static serviceDescriptor => serviceDescriptor.ServiceType == typeof(TService)))
      return;

    serviceCollection.AddSessionScoped<TService, TImplementation>();
  }

  public static void TryAddSessionScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.TryAddSessionScoped<TService, TService>();
  }

  public static void TryAddCommandScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    if (serviceCollection.Any(static serviceDescriptor => serviceDescriptor.ServiceType == typeof(TService)))
      return;

    serviceCollection.AddCommandScoped<TService, TImplementation>();
  }

  public static void TryAddCommandScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection serviceCollection
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(serviceCollection);
    serviceCollection.TryAddCommandScoped<TService, TService>();
  }

  private static IServiceCollection AddSessionCached<TService>
  (
    IServiceCollection serviceCollection,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    serviceCollection.TryAddSingleton<NuruSessionCache>();
    serviceCollection.AddSingleton(new NuruSessionServiceType(typeof(TService)));
    serviceCollection.AddTransient<TService>
    (
      serviceProvider =>
      {
        NuruSessionCache nuruSessionCache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return nuruSessionCache.GetOrCreate(typeof(TService), () => implementationFactory(nuruSessionCache.RootServiceProvider));
      }
    );
    return serviceCollection;
  }

  private static IServiceCollection AddCommandCached<TService>
  (
    IServiceCollection serviceCollection,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    serviceCollection.TryAddSingleton<NuruCommandCache>();
    serviceCollection.AddTransient<TService>
    (
      serviceProvider =>
      {
        NuruCommandCache nuruCommandCache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return nuruCommandCache.GetOrCreate(typeof(TService), serviceProvider, implementationFactory);
      }
    );
    return serviceCollection;
  }
}
