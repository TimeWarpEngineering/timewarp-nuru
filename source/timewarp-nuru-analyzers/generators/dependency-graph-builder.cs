#region Purpose
// Builds and analyzes dependency graphs for service resolution.
// Implements topological sorting (Kahn's algorithm) and circular dependency detection (DFS).
#endregion

#region Design
// - TopologicalSort uses Kahn's algorithm for deterministic output; when a cycle prevents a full sort it
//   returns the original order.
// - Framework service types are always available and are skipped when building dependency edges.
// - Scoped is compatible with Singleton because a single CLI run treats Scoped as one instance, unless the
//   Scoped service injects a session-scoped or command-scoped service (IsCaptiveScopedDependency).
// - DependsOnInvocationScope marks a scoped service that is built once per run in the run's command slot, not
//   in a process field.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class DependencyGraphBuilder
{
  public static ImmutableArray<ServiceDefinition> TopologicalSort(
    ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty || services.Length == 1)
      return services;

    Dictionary<string, ServiceDefinition> serviceByImpl = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition service in services)
    {
      serviceByImpl[NormalizeTypeName(service.ImplementationTypeName)] = service;
    }

    Dictionary<string, HashSet<string>> adjacencyList = [with(StringComparer.Ordinal)];
    Dictionary<string, int> inDegree = [with(StringComparer.Ordinal)];

    foreach (ServiceDefinition service in services)
    {
      string implName = NormalizeTypeName(service.ImplementationTypeName);
      if (!adjacencyList.ContainsKey(implName))
        adjacencyList[implName] = [with(StringComparer.Ordinal)];
      if (!inDegree.ContainsKey(implName))
        inDegree[implName] = 0;

      if (!service.ConstructorDependencyTypes.IsDefaultOrEmpty)
      {
        foreach (string depType in service.ConstructorDependencyTypes)
        {
          string normalizedDep = NormalizeTypeName(depType);

          if (FrameworkServices.IsFrameworkServiceType(depType))
            continue;

          if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? depService) ||
              TryFindServiceByServiceType(services, normalizedDep, out depService))
          {
            string depImplName = NormalizeTypeName(depService!.ImplementationTypeName);

            if (!adjacencyList.ContainsKey(depImplName))
              adjacencyList[depImplName] = [with(StringComparer.Ordinal)];

            if (adjacencyList[depImplName].Add(implName))
            {
              inDegree[implName] = inDegree.GetValueOrDefault(implName, 0) + 1;
            }
          }
        }
      }
    }

    Queue<string> queue = new();
    List<ServiceDefinition> result = [with(services.Length)];

    foreach (KeyValuePair<string, int> kvp in inDegree)
    {
      if (kvp.Value == 0)
        queue.Enqueue(kvp.Key);
    }

    while (queue.Count > 0)
    {
      string current = queue.Dequeue();
      if (serviceByImpl.TryGetValue(current, out ServiceDefinition? service))
      {
        result.Add(service);
      }

      if (adjacencyList.TryGetValue(current, out HashSet<string>? neighbors))
      {
        foreach (string neighbor in neighbors)
        {
          inDegree[neighbor]--;
          if (inDegree[neighbor] == 0)
            queue.Enqueue(neighbor);
        }
      }
    }

    if (result.Count != services.Length)
      return services;

    return [.. result];
  }

  public static ImmutableArray<string> DetectCircularDependencies(
    ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return [];

    Dictionary<string, ServiceDefinition> serviceByImpl = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition service in services)
    {
      serviceByImpl[NormalizeTypeName(service.ImplementationTypeName)] = service;
    }

    Dictionary<string, List<string>> graph = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition service in services)
    {
      string implName = NormalizeTypeName(service.ImplementationTypeName);
      if (!graph.ContainsKey(implName))
        graph[implName] = [];

      if (!service.ConstructorDependencyTypes.IsDefaultOrEmpty)
      {
        foreach (string depType in service.ConstructorDependencyTypes)
        {
          string normalizedDep = NormalizeTypeName(depType);

          if (FrameworkServices.IsFrameworkServiceType(depType))
            continue;

          if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? depService) ||
              TryFindServiceByServiceType(services, normalizedDep, out depService))
          {
            string depImplName = NormalizeTypeName(depService!.ImplementationTypeName);
            graph[implName].Add(depImplName);
          }
        }
      }
    }

    HashSet<string> visited = [with(StringComparer.Ordinal)];
    HashSet<string> recursionStack = [with(StringComparer.Ordinal)];
    HashSet<string> cycleNodes = [with(StringComparer.Ordinal)];

    foreach (string node in graph.Keys)
    {
      if (!visited.Contains(node))
      {
        DetectCyclesDFS(node, graph, visited, recursionStack, cycleNodes);
      }
    }

    return [.. cycleNodes];
  }

  private static void DetectCyclesDFS(
    string node,
    Dictionary<string, List<string>> graph,
    HashSet<string> visited,
    HashSet<string> recursionStack,
    HashSet<string> cycleNodes)
  {
    visited.Add(node);
    recursionStack.Add(node);

    if (graph.TryGetValue(node, out List<string>? neighbors))
    {
      foreach (string neighbor in neighbors)
      {
        if (!visited.Contains(neighbor))
        {
          DetectCyclesDFS(neighbor, graph, visited, recursionStack, cycleNodes);
        }
        else if (recursionStack.Contains(neighbor))
        {
          cycleNodes.Add(node);
        }
      }
    }

    recursionStack.Remove(node);
  }

  public static ImmutableArray<(string DependentService, string DependencyService, string DependentLifetime, string DependencyLifetime)> DetectLifetimeMismatches(
    ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return [];

    List<(string, string, string, string)> mismatches = [];

    Dictionary<string, ServiceDefinition> serviceByImpl = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition service in services)
    {
      serviceByImpl[NormalizeTypeName(service.ImplementationTypeName)] = service;
    }

    foreach (ServiceDefinition service in services)
    {
      if (service.ConstructorDependencyTypes.IsDefaultOrEmpty)
        continue;

      if (service.Lifetime == ServiceLifetime.Transient)
        continue;

      foreach (string depType in service.ConstructorDependencyTypes)
      {
        string normalizedDep = NormalizeTypeName(depType);

        if (FrameworkServices.IsFrameworkServiceType(depType))
          continue;

        if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? depService) ||
            TryFindServiceByServiceType(services, normalizedDep, out depService))
        {
          if (IsCaptiveDependency(service.Lifetime, depService!.Lifetime) ||
              IsCaptiveScopedDependency(service, depService, services))
          {
            mismatches.Add((
              service.ShortImplementationTypeName,
              depService.ShortImplementationTypeName,
              service.Lifetime.ToString(),
              depService.Lifetime.ToString()));
          }
        }
      }
    }

    return [.. mismatches];
  }

  private static bool IsCaptiveDependency(ServiceLifetime dependent, ServiceLifetime dependency)
  {
    if (dependent == ServiceLifetime.Transient)
      return false;

    if (dependency == ServiceLifetime.Transient)
      return true;

    if (dependent == ServiceLifetime.Singleton &&
        dependency is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped)
    {
      return true;
    }

    if (dependent == ServiceLifetime.SessionScoped &&
        dependency is ServiceLifetime.CommandScoped or ServiceLifetime.Scoped)
    {
      return true;
    }

    return false;
  }

  private static bool IsCaptiveScopedDependency(
    ServiceDefinition dependent,
    ServiceDefinition dependency,
    ImmutableArray<ServiceDefinition> services)
  {
    return dependent.Lifetime == ServiceLifetime.Singleton &&
      dependency.Lifetime == ServiceLifetime.Scoped &&
      DependsOnInvocationScope(dependency, services);
  }

  internal static bool DependsOnInvocationScope(
    ServiceDefinition service,
    ImmutableArray<ServiceDefinition> services)
  {
    return WalkInvocationScope(service, services, [with(StringComparer.Ordinal)]);
  }

  private static bool WalkInvocationScope(
    ServiceDefinition service,
    ImmutableArray<ServiceDefinition> services,
    HashSet<string> stack)
  {
    string name = NormalizeTypeName(service.ImplementationTypeName);
    if (!stack.Add(name))
      return false;

    try
    {
      if (service.ConstructorDependencyTypes.IsDefaultOrEmpty)
        return false;

      foreach (string depType in service.ConstructorDependencyTypes)
      {
        if (FrameworkServices.IsFrameworkServiceType(depType))
          continue;

        if (!TryFindServiceByServiceType(services, depType, out ServiceDefinition? dependency) &&
            !TryFindByImplementation(services, depType, out dependency))
        {
          continue;
        }

        if (dependency!.Lifetime is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped)
          return true;

        if (dependency.Lifetime == ServiceLifetime.Scoped &&
            WalkInvocationScope(dependency, services, stack))
        {
          return true;
        }
      }

      return false;
    }
    finally
    {
      stack.Remove(name);
    }
  }

  private static bool TryFindByImplementation(
    ImmutableArray<ServiceDefinition> services,
    string typeName,
    out ServiceDefinition? service)
  {
    string normalized = NormalizeTypeName(typeName);
    foreach (ServiceDefinition candidate in services)
    {
      if (NormalizeTypeName(candidate.ImplementationTypeName) == normalized)
      {
        service = candidate;
        return true;
      }
    }

    service = null;
    return false;
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  private static bool TryFindServiceByServiceType(
    ImmutableArray<ServiceDefinition> services,
    string serviceTypeName,
    out ServiceDefinition? service)
  {
    service = null;
    string normalized = NormalizeTypeName(serviceTypeName);

    foreach (ServiceDefinition s in services)
    {
      if (NormalizeTypeName(s.ServiceTypeName) == normalized)
      {
        service = s;
        return true;
      }
    }

    return false;
  }
}
