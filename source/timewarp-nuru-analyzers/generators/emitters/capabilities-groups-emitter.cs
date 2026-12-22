#region Purpose
// Emits the Groups initializer of the capabilities response: route group descriptions by path.
#endregion

#region Design
// Group descriptions sit beside the endpoints in a separate list keyed by the same path words an
// endpoint carries in GroupPath, so the endpoint shape does not change and a reader that predates
// Groups ignores it. Nothing is emitted when no group has a description, so the property stays
// null and is omitted from JSON.
// - Groups are ordered by prefix; when two group classes share a prefix the first description wins.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CapabilitiesGroupsEmitter
{
  public static void Emit(StringBuilder stringBuilder, ImmutableArray<RouteDefinition> routes)
  {
    Dictionary<string, string> descriptions = [with(StringComparer.OrdinalIgnoreCase)];
    foreach (RouteDefinition routeDefinition in routes)
    {
      if (routeDefinition.GroupDescriptionsEquatableArray.IsDefaultOrEmpty)
        continue;

      foreach (GroupDescriptionDefinition groupDescriptionDefinition in routeDefinition.GroupDescriptionsEquatableArray)
      {
        if (!descriptions.ContainsKey(groupDescriptionDefinition.Prefix))
          descriptions.Add(groupDescriptionDefinition.Prefix, groupDescriptionDefinition.Description);
      }
    }

    if (descriptions.Count == 0)
      return;

    stringBuilder.AppendLine("      Groups =");
    stringBuilder.AppendLine("      [");
    foreach (KeyValuePair<string, string> groupKeyValuePair in descriptions.OrderBy(keyValuePair => keyValuePair.Key, StringComparer.OrdinalIgnoreCase))
    {
      string[] pathParts = groupKeyValuePair.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
      string path = string.Join(", ", pathParts.Select(part => $"\"{EmitterStringUtils.EscapeForStringLiteral(part)}\""));
      stringBuilder.AppendLine("        new global::TimeWarp.Nuru.GroupCapability");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          Path = [{path}],");
      stringBuilder.AppendLine($"          Description = \"{EmitterStringUtils.EscapeForStringLiteral(groupKeyValuePair.Value)}\"");
      stringBuilder.AppendLine("        },");
    }

    stringBuilder.AppendLine("      ],");
  }
}
