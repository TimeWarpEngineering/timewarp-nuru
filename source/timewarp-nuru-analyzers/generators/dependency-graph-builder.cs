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
    foreach (ServiceDefinition serviceDefinition in services)
    {
      serviceByImpl[NormalizeTypeName(serviceDefinition.ImplementationTypeName)] = serviceDefinition;
    }

    Dictionary<string, HashSet<string>> adjacencyList = [with(StringComparer.Ordinal)];
    Dictionary<string, int> inDegree = [with(StringComparer.Ordinal)];

    foreach (ServiceDefinition serviceDefinition in services)
    {
      string implName = NormalizeTypeName(serviceDefinition.ImplementationTypeName);
      if (!adjacencyList.ContainsKey(implName))
        adjacencyList[implName] = [with(StringComparer.Ordinal)];
      if (!inDegree.ContainsKey(implName))
        inDegree[implName] = 0;

      if (!serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
        {
          string normalizedDep = NormalizeTypeName(constructorParameter.TypeName);

          if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
            continue;

          if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? dependencyServiceDefinition) ||
              TryFindServiceByServiceType(services, normalizedDep, out dependencyServiceDefinition))
          {
            string depImplName = NormalizeTypeName(dependencyServiceDefinition!.ImplementationTypeName);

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

    foreach (KeyValuePair<string, int> keyValuePair in inDegree)
    {
      if (keyValuePair.Value == 0)
        queue.Enqueue(keyValuePair.Key);
    }

    while (queue.Count > 0)
    {
      string current = queue.Dequeue();
      if (serviceByImpl.TryGetValue(current, out ServiceDefinition? readyServiceDefinition))
      {
        result.Add(readyServiceDefinition);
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
    foreach (ServiceDefinition serviceDefinition in services)
    {
      serviceByImpl[NormalizeTypeName(serviceDefinition.ImplementationTypeName)] = serviceDefinition;
    }

    Dictionary<string, List<string>> graph = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition serviceDefinition in services)
    {
      string implName = NormalizeTypeName(serviceDefinition.ImplementationTypeName);
      if (!graph.ContainsKey(implName))
        graph[implName] = [];

      if (!serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
        {
          string normalizedDep = NormalizeTypeName(constructorParameter.TypeName);

          if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
            continue;

          if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? dependencyServiceDefinition) ||
              TryFindServiceByServiceType(services, normalizedDep, out dependencyServiceDefinition))
          {
            string depImplName = NormalizeTypeName(dependencyServiceDefinition!.ImplementationTypeName);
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
    foreach (ServiceDefinition serviceDefinition in services)
    {
      serviceByImpl[NormalizeTypeName(serviceDefinition.ImplementationTypeName)] = serviceDefinition;
    }

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
        continue;

      if (serviceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        continue;

      foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
      {
        string normalizedDep = NormalizeTypeName(constructorParameter.TypeName);

        if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
          continue;

        if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? dependencyServiceDefinition) ||
            TryFindServiceByServiceType(services, normalizedDep, out dependencyServiceDefinition))
        {
          if (IsCaptiveDependency(serviceDefinition.ServiceLifetime, dependencyServiceDefinition!.ServiceLifetime) ||
              IsCaptiveScopedDependency(serviceDefinition, dependencyServiceDefinition, services))
          {
            mismatches.Add((
              serviceDefinition.ShortImplementationTypeName,
              dependencyServiceDefinition.ShortImplementationTypeName,
              serviceDefinition.ServiceLifetime.ToString(),
              dependencyServiceDefinition.ServiceLifetime.ToString()));
          }
        }
      }
    }

    return [.. mismatches];
  }

  private static bool IsCaptiveDependency(ServiceLifetime dependentServiceLifetime, ServiceLifetime dependencyServiceLifetime)
  {
    if (dependentServiceLifetime == ServiceLifetime.Transient)
      return false;

    if (dependencyServiceLifetime == ServiceLifetime.Transient)
      return true;

    if (dependentServiceLifetime == ServiceLifetime.Singleton &&
        dependencyServiceLifetime is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped)
    {
      return true;
    }

    if (dependentServiceLifetime == ServiceLifetime.SessionScoped &&
        dependencyServiceLifetime is ServiceLifetime.CommandScoped or ServiceLifetime.Scoped)
    {
      return true;
    }

    return false;
  }

  private static bool IsCaptiveScopedDependency(
    ServiceDefinition dependentServiceDefinition,
    ServiceDefinition dependencyServiceDefinition,
    ImmutableArray<ServiceDefinition> services)
  {
    return dependentServiceDefinition.ServiceLifetime == ServiceLifetime.Singleton &&
      dependencyServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped &&
      DependsOnInvocationScope(dependencyServiceDefinition, services);
  }

  internal static bool DependsOnInvocationScope(
    ServiceDefinition serviceDefinition,
    ImmutableArray<ServiceDefinition> services)
  {
    return WalkInvocationScope(serviceDefinition, services, [with(StringComparer.Ordinal)]);
  }

  private static bool WalkInvocationScope(
    ServiceDefinition serviceDefinition,
    ImmutableArray<ServiceDefinition> services,
    HashSet<string> stack)
  {
    string name = NormalizeTypeName(serviceDefinition.ImplementationTypeName);
    if (!stack.Add(name))
      return false;

    try
    {
      if (serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
        return false;

      foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
      {
        if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
          continue;

        if (!TryFindServiceByServiceType(services, constructorParameter.TypeName, out ServiceDefinition? dependencyServiceDefinition) &&
            !TryFindByImplementation(services, constructorParameter.TypeName, out dependencyServiceDefinition))
        {
          continue;
        }

        if (dependencyServiceDefinition!.ServiceLifetime is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped)
          return true;

        if (dependencyServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped &&
            WalkInvocationScope(dependencyServiceDefinition, services, stack))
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
    out ServiceDefinition? serviceDefinition)
  {
    string normalized = NormalizeTypeName(typeName);
    foreach (ServiceDefinition candidateServiceDefinition in services)
    {
      if (NormalizeTypeName(candidateServiceDefinition.ImplementationTypeName) == normalized)
      {
        serviceDefinition = candidateServiceDefinition;
        return true;
      }
    }

    serviceDefinition = null;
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
    out ServiceDefinition? serviceDefinition)
  {
    serviceDefinition = null;
    string normalized = NormalizeTypeName(serviceTypeName);

    foreach (ServiceDefinition sServiceDefinition in services)
    {
      if (NormalizeTypeName(sServiceDefinition.ServiceTypeName) == normalized)
      {
        serviceDefinition = sServiceDefinition;
        return true;
      }
    }

    return false;
  }
}
