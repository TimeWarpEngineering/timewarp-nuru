#region Purpose
// Builds and analyzes dependency graphs for service resolution.
// Implements circular dependency detection (DFS).
#endregion

#region Design
// - Framework service types are always available and are skipped when building dependency edges.
// - Scoped is compatible with Singleton because a single CLI run shares the process instance.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class DependencyGraphBuilder
{
  public static ImmutableArray<string> DetectCircularDependencies(
    ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return [];

    Dictionary<string, ServiceDefinition> serviceByImpl = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition serviceDefinition in services)
    {
      serviceByImpl[CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ImplementationTypeName)] = serviceDefinition;
    }

    Dictionary<string, List<string>> graph = [with(StringComparer.Ordinal)];
    foreach (ServiceDefinition serviceDefinition in services)
    {
      string implName = CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ImplementationTypeName);
      if (!graph.ContainsKey(implName))
        graph[implName] = [];

      if (!serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
        {
          string normalizedDep = CSharpIdentifierUtils.WithoutGlobalPrefix(constructorParameter.TypeName);

          if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
            continue;

          if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? dependencyServiceDefinition) ||
              TryFindServiceByServiceType(services, normalizedDep, out dependencyServiceDefinition))
          {
            string depImplName = CSharpIdentifierUtils.WithoutGlobalPrefix(dependencyServiceDefinition!.ImplementationTypeName);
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
      serviceByImpl[CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ImplementationTypeName)] = serviceDefinition;
    }

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
        continue;

      if (serviceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        continue;

      foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
      {
        string normalizedDep = CSharpIdentifierUtils.WithoutGlobalPrefix(constructorParameter.TypeName);

        if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
          continue;

        if (serviceByImpl.TryGetValue(normalizedDep, out ServiceDefinition? dependencyServiceDefinition) ||
            TryFindServiceByServiceType(services, normalizedDep, out dependencyServiceDefinition))
        {
          if (IsCaptiveDependency(serviceDefinition.ServiceLifetime, dependencyServiceDefinition!.ServiceLifetime))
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

    return false;
  }

  private static bool TryFindServiceByServiceType(
    ImmutableArray<ServiceDefinition> services,
    string serviceTypeName,
    out ServiceDefinition? serviceDefinition)
  {
    serviceDefinition = null;
    string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(serviceTypeName);

    foreach (ServiceDefinition sServiceDefinition in services)
    {
      if (CSharpIdentifierUtils.WithoutGlobalPrefix(sServiceDefinition.ServiceTypeName) == normalized)
      {
        serviceDefinition = sServiceDefinition;
        return true;
      }
    }

    return false;
  }
}
