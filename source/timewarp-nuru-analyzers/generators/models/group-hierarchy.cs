#region Purpose
// Group tree model for capabilities emission: separates grouped from ungrouped routes by GroupPrefix.
#endregion

#region Design
// - Group prefixes are split on spaces and matched case-insensitively; a null, empty or whitespace-only
//   prefix puts the route in `UngroupedRoutes`.
// - Each route lands in the deepest group of its prefix (not in ancestor groups).
// - Output is sorted for determinism: groups by name and routes by `FullPattern`, both case-insensitive, recursively.
#endregion

namespace TimeWarp.Nuru.Generators;

internal sealed class GroupNode(string name)
{
  public string Name { get; } = name;

  public List<GroupNode> Children { get; } = [];

  public List<RouteDefinition> Routes { get; } = [];
}

internal sealed record GroupHierarchyResult(
  IReadOnlyList<GroupNode> RootGroups,
  IReadOnlyList<RouteDefinition> UngroupedRoutes);

internal static class GroupHierarchyBuilder
{
  public static GroupHierarchyResult BuildHierarchy(IEnumerable<RouteDefinition> routes)
  {
    List<RouteDefinition> ungrouped = [];
    Dictionary<string, GroupNode> rootGroupsByName = [with(StringComparer.OrdinalIgnoreCase)];

    foreach (RouteDefinition routeDefinition in routes)
    {
      if (string.IsNullOrEmpty(routeDefinition.GroupPrefix))
      {
        ungrouped.Add(routeDefinition);
        continue;
      }

      string[] segments = routeDefinition.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

      if (segments.Length == 0)
      {
        ungrouped.Add(routeDefinition);
        continue;
      }

      string rootName = segments[0];
      if (!rootGroupsByName.TryGetValue(rootName, out GroupNode? currentGroupNode))
      {
        currentGroupNode = new GroupNode(rootName);
        rootGroupsByName[rootName] = currentGroupNode;
      }

      for (int i = 1; i < segments.Length; i++)
      {
        string childName = segments[i];
        GroupNode? childGroupNode = currentGroupNode.Children.Find(groupNode =>
          string.Equals(groupNode.Name, childName, StringComparison.OrdinalIgnoreCase));

        if (childGroupNode is null)
        {
          childGroupNode = new GroupNode(childName);
          currentGroupNode.Children.Add(childGroupNode);
        }

        currentGroupNode = childGroupNode;
      }

      currentGroupNode.Routes.Add(routeDefinition);
    }

    List<GroupNode> rootGroups = [.. rootGroupsByName.Values.OrderBy(groupNode => groupNode.Name, StringComparer.OrdinalIgnoreCase)];
    SortGroupsRecursively(rootGroups);

    return new GroupHierarchyResult(rootGroups, ungrouped);
  }

  private static void SortGroupsRecursively(List<GroupNode> groups)
  {
    foreach (GroupNode groupNode in groups)
    {
      groupNode.Children.Sort((eachGroupNode, itemGroupNode) => string.Compare(eachGroupNode.Name, itemGroupNode.Name, StringComparison.OrdinalIgnoreCase));
      groupNode.Routes.Sort((routeDefinition, eachRouteDefinition) => string.Compare(routeDefinition.FullPattern, eachRouteDefinition.FullPattern, StringComparison.OrdinalIgnoreCase));
      SortGroupsRecursively(groupNode.Children);
    }
  }
}
