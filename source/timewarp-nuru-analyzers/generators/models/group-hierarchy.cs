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

    foreach (RouteDefinition route in routes)
    {
      if (string.IsNullOrEmpty(route.GroupPrefix))
      {
        ungrouped.Add(route);
        continue;
      }

      string[] segments = route.GroupPrefix.Split(' ', StringSplitOptions.RemoveEmptyEntries);

      if (segments.Length == 0)
      {
        ungrouped.Add(route);
        continue;
      }

      string rootName = segments[0];
      if (!rootGroupsByName.TryGetValue(rootName, out GroupNode? currentNode))
      {
        currentNode = new GroupNode(rootName);
        rootGroupsByName[rootName] = currentNode;
      }

      for (int i = 1; i < segments.Length; i++)
      {
        string childName = segments[i];
        GroupNode? childNode = currentNode.Children.Find(c =>
          string.Equals(c.Name, childName, StringComparison.OrdinalIgnoreCase));

        if (childNode is null)
        {
          childNode = new GroupNode(childName);
          currentNode.Children.Add(childNode);
        }

        currentNode = childNode;
      }

      currentNode.Routes.Add(route);
    }

    List<GroupNode> rootGroups = [.. rootGroupsByName.Values.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase)];
    SortGroupsRecursively(rootGroups);

    return new GroupHierarchyResult(rootGroups, ungrouped);
  }

  private static void SortGroupsRecursively(List<GroupNode> groups)
  {
    foreach (GroupNode group in groups)
    {
      group.Children.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
      group.Routes.Sort((a, b) => string.Compare(a.FullPattern, b.FullPattern, StringComparison.OrdinalIgnoreCase));
      SortGroupsRecursively(group.Children);
    }
  }
}
