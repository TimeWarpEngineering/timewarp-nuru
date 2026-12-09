#region Purpose
// Name-based classification of IServiceCollection APIs the source-gen DI model can lower.
#endregion

#region Design
// Whitelist primitives (Add{Lifetime} / TryAdd{Lifetime}), never user method names.
// AddLogging / AddHttpClient stay special-cased elsewhere and are not lowered here.
// - SessionScoped and CommandScoped contain "Scoped", so they must be matched before AddScoped.
// - TryAdd variants are replayed in order against the accumulated model.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ServiceRegistrationMethods
{
  internal static readonly HashSet<string> LifetimeAdds =
    [
      with(StringComparer.Ordinal),
      "AddTransient",
      "AddScoped",
      "AddSingleton",
      "AddSessionScoped",
      "AddCommandScoped"
    ];

  internal static readonly HashSet<string> TryAdds =
    [
      with(StringComparer.Ordinal),
      "TryAddTransient",
      "TryAddScoped",
      "TryAddSingleton",
      "TryAddSessionScoped",
      "TryAddCommandScoped"
    ];

  internal static readonly HashSet<string> SpecialCased =
    [with(StringComparer.Ordinal), "AddLogging", "AddHttpClient"];

  internal static bool IsLifetimeAdd(string methodName) => LifetimeAdds.Contains(methodName);

  internal static bool IsTryAdd(string methodName) => TryAdds.Contains(methodName);

  internal static bool IsSpecialCased(string methodName) => SpecialCased.Contains(methodName);

  internal static bool TryGetLifetime(string methodName, out ServiceLifetime serviceLifetime, out bool isTryAdd)
  {
    isTryAdd = IsTryAdd(methodName);
    if (!IsLifetimeAdd(methodName) && !isTryAdd)
    {
      serviceLifetime = ServiceLifetime.Transient;
      return false;
    }

    if (methodName.Contains("SessionScoped", StringComparison.Ordinal))
      serviceLifetime = ServiceLifetime.SessionScoped;
    else if (methodName.Contains("CommandScoped", StringComparison.Ordinal))
      serviceLifetime = ServiceLifetime.CommandScoped;
    else if (methodName.Contains("Singleton", StringComparison.Ordinal))
      serviceLifetime = ServiceLifetime.Singleton;
    else if (methodName.Contains("Scoped", StringComparison.Ordinal))
      serviceLifetime = ServiceLifetime.Scoped;
    else
      serviceLifetime = ServiceLifetime.Transient;

    return true;
  }
}
