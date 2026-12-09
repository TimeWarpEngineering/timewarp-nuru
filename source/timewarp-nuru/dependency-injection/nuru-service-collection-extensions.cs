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
    this IServiceCollection services
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    return AddSessionCached<TService>
    (
      services,
      static root => ActivatorUtilities.CreateInstance<TImplementation>(root)
    );
  }

  public static IServiceCollection AddSessionScoped<TService>
  (
    this IServiceCollection services,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddSessionCached(services, implementationFactory);
  }

  public static IServiceCollection AddSessionScoped<TService, TImplementation>
  (
    this IServiceCollection services,
    Func<IServiceProvider, TImplementation> implementationFactory
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddSessionCached<TService>(services, implementationFactory);
  }

  public static IServiceCollection AddSessionScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection services
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    return AddSessionScoped<TService, TService>(services);
  }

  public static IServiceCollection AddSessionScoped
  (
    this IServiceCollection services,
    Type serviceType,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType
  )
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationType);
    services.TryAddSingleton<NuruSessionCache>();
    services.AddSingleton(new NuruSessionServiceType(serviceType));
    ObjectFactory objectFactory = ActivatorUtilities.CreateFactory(implementationType, Type.EmptyTypes);
    services.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruSessionCache cache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return cache.GetOrCreate(serviceType, () => objectFactory(cache.Root, null)!);
      }
    );
    return services;
  }

  public static IServiceCollection AddSessionScoped
  (
    this IServiceCollection services,
    Type serviceType,
    Func<IServiceProvider, object> implementationFactory
  )
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    services.TryAddSingleton<NuruSessionCache>();
    services.AddSingleton(new NuruSessionServiceType(serviceType));
    services.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruSessionCache cache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return cache.GetOrCreate(serviceType, () => implementationFactory(cache.Root));
      }
    );
    return services;
  }

  public static IServiceCollection AddSessionScoped<TService>
  (
    this IServiceCollection services,
    TService implementationInstance
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(implementationInstance);
    return AddSessionCached<TService>(services, _ => implementationInstance);
  }

  public static IServiceCollection AddCommandScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection services
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    return AddCommandCached<TService>
    (
      services,
      static provider => ActivatorUtilities.CreateInstance<TImplementation>(provider)
    );
  }

  public static IServiceCollection AddCommandScoped<TService>
  (
    this IServiceCollection services,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddCommandCached(services, implementationFactory);
  }

  public static IServiceCollection AddCommandScoped<TService, TImplementation>
  (
    this IServiceCollection services,
    Func<IServiceProvider, TImplementation> implementationFactory
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    return AddCommandCached<TService>(services, implementationFactory);
  }

  public static IServiceCollection AddCommandScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection services
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    return AddCommandScoped<TService, TService>(services);
  }

  public static IServiceCollection AddCommandScoped
  (
    this IServiceCollection services,
    Type serviceType,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType
  )
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationType);
    services.TryAddSingleton<NuruCommandCache>();
    ObjectFactory objectFactory = ActivatorUtilities.CreateFactory(implementationType, Type.EmptyTypes);
    services.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruCommandCache cache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return cache.GetOrCreate(serviceType, serviceProvider, provider => objectFactory(provider, null)!);
      }
    );
    return services;
  }

  public static IServiceCollection AddCommandScoped
  (
    this IServiceCollection services,
    Type serviceType,
    Func<IServiceProvider, object> implementationFactory
  )
  {
    ArgumentNullException.ThrowIfNull(services);
    ArgumentNullException.ThrowIfNull(serviceType);
    ArgumentNullException.ThrowIfNull(implementationFactory);
    services.TryAddSingleton<NuruCommandCache>();
    services.AddTransient
    (
      serviceType,
      serviceProvider =>
      {
        NuruCommandCache cache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return cache.GetOrCreate(serviceType, serviceProvider, implementationFactory);
      }
    );
    return services;
  }

  public static void TryAddSessionScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection services
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    if (services.Any(static descriptor => descriptor.ServiceType == typeof(TService)))
      return;

    services.AddSessionScoped<TService, TImplementation>();
  }

  public static void TryAddSessionScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection services
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    services.TryAddSessionScoped<TService, TService>();
  }

  public static void TryAddCommandScoped<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>
  (
    this IServiceCollection services
  )
    where TService : class
    where TImplementation : class, TService
  {
    ArgumentNullException.ThrowIfNull(services);
    if (services.Any(static descriptor => descriptor.ServiceType == typeof(TService)))
      return;

    services.AddCommandScoped<TService, TImplementation>();
  }

  public static void TryAddCommandScoped<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TService>
  (
    this IServiceCollection services
  )
    where TService : class
  {
    ArgumentNullException.ThrowIfNull(services);
    services.TryAddCommandScoped<TService, TService>();
  }

  private static IServiceCollection AddSessionCached<TService>
  (
    IServiceCollection services,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    services.TryAddSingleton<NuruSessionCache>();
    services.AddSingleton(new NuruSessionServiceType(typeof(TService)));
    services.AddTransient<TService>
    (
      serviceProvider =>
      {
        NuruSessionCache cache = serviceProvider.GetRequiredService<NuruSessionCache>();
        return cache.GetOrCreate(typeof(TService), () => implementationFactory(cache.Root));
      }
    );
    return services;
  }

  private static IServiceCollection AddCommandCached<TService>
  (
    IServiceCollection services,
    Func<IServiceProvider, TService> implementationFactory
  )
    where TService : class
  {
    services.TryAddSingleton<NuruCommandCache>();
    services.AddTransient<TService>
    (
      serviceProvider =>
      {
        NuruCommandCache cache = serviceProvider.GetRequiredService<NuruCommandCache>();
        return cache.GetOrCreate(typeof(TService), serviceProvider, implementationFactory);
      }
    );
    return services;
  }
}
