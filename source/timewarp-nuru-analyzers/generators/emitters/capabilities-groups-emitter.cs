#region Purpose
// Emits the Groups initializer of the capabilities response: route group descriptions by path.
#endregion

#region Design
// Group descriptions sit beside the endpoints in a separate list keyed by the same path words an
// endpoint carries in GroupPath, so the endpoint shape does not change and a reader that predates
// Groups ignores it. Nothing is emitted when no group has a description, so the property stays
// null and is omitted from JSON.
#endregion

namespace TimeWarp.Nuru.Generators;

/// <summary>
/// Emits the <c>Groups</c> member of the generated CapabilitiesResponse initializer.
/// </summary>
internal static class CapabilitiesGroupsEmitter
{
  /// <summary>
  /// Emits the Groups initializer: one GroupCapability per group prefix that declares a description,
  /// ordered by prefix. The first description wins when two group classes share a prefix.
  /// Nothing is emitted when no group has a description, so the property stays null.
  /// </summary>
  public static void Emit(StringBuilder sb, ImmutableArray<RouteDefinition> routes)
  {
    Dictionary<string, string> descriptions = [with(StringComparer.OrdinalIgnoreCase)];
    foreach (RouteDefinition route in routes)
    {
      if (route.GroupDescriptions.IsDefaultOrEmpty)
        continue;

      foreach (GroupDescriptionDefinition group in route.GroupDescriptions)
      {
        if (!descriptions.ContainsKey(group.Prefix))
          descriptions.Add(group.Prefix, group.Description);
      }
    }

    if (descriptions.Count == 0)
      return;

    sb.AppendLine("      Groups =");
    sb.AppendLine("      [");
    foreach (KeyValuePair<string, string> group in descriptions.OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
    {
      string[] pathParts = group.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      string path = string.Join(", ", pathParts.Select(part => $"\"{EmitterStringUtils.EscapeForStringLiteral(part)}\""));
      sb.AppendLine("        new global::TimeWarp.Nuru.GroupCapability");
      sb.AppendLine("        {");
      sb.AppendLine($"          Path = [{path}],");
      sb.AppendLine($"          Description = \"{EmitterStringUtils.EscapeForStringLiteral(group.Value)}\"");
      sb.AppendLine("        },");
    }

    sb.AppendLine("      ],");
  }
}
