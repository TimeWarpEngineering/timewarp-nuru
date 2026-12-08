#region Purpose
// Machine-readable catalog of a CLI's endpoints returned by `--capabilities` for AI agent discovery.
#endregion

#region Design
// This is the wire contract for agent discovery, serialized by CapabilitiesJsonSerializerContext
// and produced by the generator's CapabilitiesEmitter at compile time, so the catalog costs no
// reflection. Additions stay optional (nullable, omitted when null) and go last so documents from
// older CLIs still deserialize. `required` on a member is a statement that every producer
// supplies it. The invocation object is identical in every document, so an agent learns the
// --json-args transport from the catalog itself.
#endregion

namespace TimeWarp.Nuru;

/// <summary>
/// Machine-readable metadata about CLI capabilities for AI agent discovery.
/// Returned by the <c>--capabilities</c> flag, and in process by <see cref="NuruApp.Capabilities"/>.
/// </summary>
public sealed class CapabilitiesResponse
{
  public required string Name { get; init; }
  public required string Version { get; init; }
  public string? Description { get; init; }
  public CapabilitiesFilter? Filter { get; init; }
  public required IReadOnlyList<EndpointCapability> Endpoints { get; init; }

  // Omitted from JSON when null (WhenWritingNull), so a document without this property still loads.
  public InvocationCapability? Invocation { get; init; }

  /// <summary>
  /// Route groups that declare a description (<see cref="NuruRouteGroupAttribute.Description"/>), ordered by path.
  /// Null when no group has one, and then omitted from JSON.
  /// </summary>
  public IReadOnlyList<GroupCapability>? Groups { get; init; }

  /// <summary>
  /// Returns the endpoints whose group path starts with <paramref name="groupFilter"/>.
  /// </summary>
  /// <remarks>
  /// Segments are separated by <c>.</c> or space (<c>admin.config</c> or <c>admin config</c>) and each
  /// segment is compared ignoring case, the same rule <c>--capabilities --group-filter</c> uses.
  /// A blank filter keeps every endpoint. The result carries <see cref="Filter"/> set to the filter.
  /// </remarks>
  /// <param name="groupFilter">Group prefix, dot- or space-separated.</param>
  /// <returns>A new response with the matching endpoints.</returns>
  public CapabilitiesResponse FilterByGroup(string groupFilter)
  {
    ArgumentNullException.ThrowIfNull(groupFilter);

    string[] groupParts = groupFilter.Split(['.', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    EndpointCapability[] endpoints =
    [
      .. Endpoints.Where(e => StartsWithGroup(e.GroupPath, groupParts))
    ];
    GroupCapability[]? groups = Groups is null ? null : [.. Groups.Where(g => StartsWithGroup(g.Path, groupParts))];

    return new CapabilitiesResponse
    {
      Name = Name,
      Version = Version,
      Description = Description,
      Filter = new CapabilitiesFilter { Group = groupFilter },
      Endpoints = Array.AsReadOnly(endpoints),
      Invocation = Invocation,
      Groups = groups is null || groups.Length == 0 ? null : Array.AsReadOnly(groups)
    };
  }

  private static bool StartsWithGroup(IReadOnlyList<string> path, string[] groupParts) =>
    path.Count >= groupParts.Length &&
    groupParts.Zip(path).All(p => string.Equals(p.First, p.Second, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// A route group and its description, from <see cref="NuruRouteGroupAttribute.Description"/>.
/// </summary>
public sealed class GroupCapability
{
  /// <summary>
  /// The group's segments from the root group down, the same words an endpoint in this group
  /// carries in <see cref="EndpointCapability.GroupPath"/> (for example <c>["admin", "config"]</c>).
  /// </summary>
  public required IReadOnlyList<string> Path { get; init; }

  /// <summary>The group description.</summary>
  public required string Description { get; init; }
}

/// <summary>
/// Transport an agent uses to pass argument values for every generated app.
/// The same object is emitted on every <c>--capabilities</c> document.
/// </summary>
public sealed class InvocationCapability
{
  /// <summary>Flag an agent passes. The value is <c>-</c>, <c>@path</c>, or an inline JSON object.</summary>
  public const string JsonArgsFlag = "--json-args";

  /// <summary>Value of <see cref="JsonArgs"/> that reads stdin to EOF.</summary>
  public const string StdinValue = "-";

  /// <summary>Prefix on a <see cref="JsonArgs"/> value that names a filesystem path.</summary>
  public const string FilePrefixValue = "@";

  /// <summary>Merge rule: an argv value for the same name replaces the JSON value.</summary>
  public const string ArgvOverridesJsonMerge = "argvOverridesJson";

  /// <summary>Unknown JSON keys are an error.</summary>
  public const string UnknownKeysError = "error";

  public required string JsonArgs { get; init; }
  public required string Stdin { get; init; }
  public required string FilePrefix { get; init; }
  public required string Merge { get; init; }
  public required string UnknownKeys { get; init; }

  /// <summary>
  /// The invocation object every generated app emits.
  /// </summary>
  public static InvocationCapability Standard { get; } = new()
  {
    JsonArgs = JsonArgsFlag,
    Stdin = StdinValue,
    FilePrefix = FilePrefixValue,
    Merge = ArgvOverridesJsonMerge,
    UnknownKeys = UnknownKeysError
  };
}

/// <summary>
/// Filter metadata indicating which endpoints were included in the response.
/// </summary>
public sealed class CapabilitiesFilter
{
  public string? Group { get; init; }
}

/// <summary>
/// Metadata for a single CLI endpoint (command or query).
/// </summary>
public sealed class EndpointCapability
{
  public required string Pattern { get; init; }
  public required IReadOnlyList<string> GroupPath { get; init; }
  public IReadOnlyList<string> Aliases { get; init; } = [];
  public string? Description { get; init; }
  public required EndpointKind Kind { get; init; }
  public required IReadOnlyList<ParameterCapability> Parameters { get; init; }
  public required IReadOnlyList<OptionCapability> Options { get; init; }

  // Routes without examples serialize with no examples member
  // (DefaultIgnoreCondition.WhenWritingNull on the serializer context omits it).
  public IReadOnlyList<ExampleCapability>? Examples { get; init; }

  // Last property, so it is the only addition to each endpoint in existing documents.
  // Nullable so a document from a CLI that predates it still loads.
  public ReturnTypeCapability? ReturnType { get; init; }

  /// <summary>
  /// The endpoint's <see cref="TimeWarp.Contracts.DestructiveAttribute"/>: true for <c>[Destructive]</c>,
  /// false for <c>[Destructive(false)]</c>. Null without the attribute, and then omitted from JSON.
  /// </summary>
  public bool? Destructive { get; init; }

  /// <summary>
  /// True when the route always runs in the CLI process (<see cref="LocalOnlyAttribute"/> or
  /// <c>.LocalOnly()</c>): a served app never forwards it. Null otherwise, and then omitted from JSON.
  /// </summary>
  public bool? LocalOnly { get; init; }

  /// <summary>
  /// The endpoint's <see cref="TimeWarp.Contracts.OpenWorldAttribute"/>: true when the route reaches
  /// outside the app (the web, a remote service), false when it works only on local state. Null without
  /// the attribute, and then omitted from JSON.
  /// </summary>
  public bool? OpenWorld { get; init; }

  /// <summary>
  /// Human-readable title. An <c>[Operation]</c> endpoint uses
  /// <see cref="TimeWarp.Contracts.OperationAttribute.Title"/> (blank or whitespace is none).
  /// A <c>[NuruRoute]</c> class with no operation uses <see cref="System.ComponentModel.DisplayNameAttribute"/>.
  /// Null when unset, and then omitted from JSON.
  /// </summary>
  public string? Title { get; init; }
}

/// <summary>
/// What an endpoint's handler returns, so a host that maps the endpoint to another protocol
/// knows whether to expect no value, a scalar, or a JSON document.
/// </summary>
public sealed class ReturnTypeCapability
{
  /// <summary>
  /// CLR type name of the result, without <c>global::</c> (for example <c>string</c>,
  /// <c>MyApp.Report</c>, or <c>void</c>). For an async handler this is the awaited type.
  /// </summary>
  public required string Name { get; init; }

  /// <summary>How the CLI writes this result.</summary>
  public required ReturnTypeKind Kind { get; init; }
}

/// <summary>
/// How the CLI writes an endpoint's result. Matches the generated output strategy.
/// </summary>
[JsonConverter(typeof(ReturnTypeKindConverter))]
public enum ReturnTypeKind
{
  /// <summary>No value: <c>void</c>, <c>Task</c>, or <c>TimeWarp.Mediator.Unit</c>.</summary>
  Unit,

  /// <summary>
  /// A scalar written as text: string, numeric, bool, char, Guid, date and time types, TimeSpan.
  /// </summary>
  Primitive,

  /// <summary>Any other type. The CLI serializes it as JSON.</summary>
  Json
}

/// <summary>
/// Serializes <see cref="ReturnTypeKind"/> enum values using camelCase naming.
/// </summary>
public sealed class ReturnTypeKindConverter : JsonStringEnumConverter<ReturnTypeKind>
{
  public ReturnTypeKindConverter() : base(JsonNamingPolicy.CamelCase) { }
}

/// <summary>
/// The kind of endpoint, indicating AI agent safety level.
/// </summary>
[JsonConverter(typeof(EndpointKindConverter))]
public enum EndpointKind
{
  Query,
  Command,
  IdempotentCommand,
  Unspecified
}

/// <summary>
/// Serializes <see cref="EndpointKind"/> enum values using camelCase naming.
/// </summary>
public sealed class EndpointKindConverter : JsonStringEnumConverter<EndpointKind>
{
  public EndpointKindConverter() : base(JsonNamingPolicy.CamelCase) { }
}

/// <summary>
/// Metadata for a positional parameter.
/// </summary>
public sealed class ParameterCapability
{
  public required string Name { get; init; }
  public required string Type { get; init; }
  public bool Required { get; init; } = true;
  public bool IsCatchAll { get; init; }
  public string? Description { get; init; }
  public string? DefaultValue { get; init; }
  public IReadOnlyList<string>? AllowedValues { get; init; }
}

/// <summary>
/// Metadata for an option (flag or named argument).
/// </summary>
public sealed class OptionCapability
{
  public required string Name { get; init; }
  public string? Alias { get; init; }
  public required string Type { get; init; }
  public bool Required { get; init; }
  public bool IsFlag { get; init; }
  public bool IsRepeated { get; init; }
  public string? Description { get; init; }
  public string? DefaultValue { get; init; }
  public IReadOnlyList<string>? AllowedValues { get; init; }

  /// <summary>
  /// JSON Schema of a member that binds as one JSON value (<see cref="Type"/> <c>json ...</c>), exported
  /// from the type the <c>--json-args</c> binder deserializes into. Null for other members, and then
  /// omitted from JSON.
  /// </summary>
  public JsonElement? Schema { get; init; }
}

/// <summary>
/// A concrete usage example for an endpoint, declared via <c>[NuruRouteExample]</c>
/// (Endpoint DSL) or <c>.WithExample()</c> (Fluent DSL).
/// </summary>
public sealed class ExampleCapability
{
  public required string Command { get; init; }
  public string? Description { get; init; }
}
