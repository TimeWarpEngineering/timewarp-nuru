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
// - FilterByGroup splits the filter on '.', space or tab and matches group path segments by prefix,
//   ignoring case, the same rule `--capabilities --group-filter` uses. A blank filter keeps every
//   endpoint. The result records the filter and drops groups outside it.
// - Null optional members (Groups, Examples, ReturnType, Destructive, LocalOnly, OpenWorld, Title,
//   Details, Schema) mean "not declared" and are omitted from JSON rather than written as false or empty.
// - LiteralWords contains the main spelling's literal words, including the group prefix. An empty array
//   means no literal words. Null means the document came from an older CLI.
// - Invocation.Standard is the single object every generated app emits: argv values override JSON
//   values for the same name, and unknown JSON keys are an error.
// - ReturnTypeKind mirrors the generated output strategy: Unit is no value, Primitive is a scalar
//   written as text, Json is any other type serialized as JSON. Name is the awaited type for async
//   handlers.
// - EndpointKind is the agent safety level of a route: Query, Command, IdempotentCommand or Unspecified.
// - Enums serialize as camelCase strings through their own converters.
#endregion

namespace TimeWarp.Nuru;

public sealed class CapabilitiesResponse
{
  public required string Name { get; init; }
  public required string Version { get; init; }
  public string? Description { get; init; }
  [TypeStemIdentifier("Serialized JSON member name in --capabilities output and the search index")]
  public CapabilitiesFilter? Filter { get; init; }
  public required IReadOnlyList<EndpointCapability> Endpoints { get; init; }

  [TypeStemIdentifier("Serialized JSON member name in --capabilities output and the search index")]
  public InvocationCapability? Invocation { get; init; }

  public IReadOnlyList<GroupCapability>? Groups { get; init; }

  public CapabilitiesResponse FilterByGroup(string groupFilter)
  {
    ArgumentNullException.ThrowIfNull(groupFilter);

    string[] groupParts = groupFilter.Split(['.', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    EndpointCapability[] endpoints =
    [
      .. Endpoints.Where(endpointCapability => StartsWithGroup(endpointCapability.GroupPath, groupParts))
    ];
    GroupCapability[]? groups = Groups is null ? null : [.. Groups.Where(groupCapability => StartsWithGroup(groupCapability.Path, groupParts))];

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

public sealed class GroupCapability
{
  public required IReadOnlyList<string> Path { get; init; }

  public required string Description { get; init; }
}

public sealed class InvocationCapability
{
  public const string JsonArgsFlag = "--json-args";

  public const string StdinValue = "-";

  public const string FilePrefixValue = "@";

  public const string ArgvOverridesJsonMerge = "argvOverridesJson";

  public const string UnknownKeysError = "error";

  public required string JsonArgs { get; init; }
  public required string Stdin { get; init; }
  public required string FilePrefix { get; init; }
  public required string Merge { get; init; }
  public required string UnknownKeys { get; init; }

  public static InvocationCapability StandardInvocationCapability { get; } = new()
  {
    JsonArgs = JsonArgsFlag,
    Stdin = StdinValue,
    FilePrefix = FilePrefixValue,
    Merge = ArgvOverridesJsonMerge,
    UnknownKeys = UnknownKeysError
  };
}

public sealed class CapabilitiesFilter
{
  public string? Group { get; init; }
}

public sealed class EndpointCapability
{
  public required string Pattern { get; init; }
  public required IReadOnlyList<string> GroupPath { get; init; }
  public IReadOnlyList<string> Aliases { get; init; } = [];
  public string? Description { get; init; }
  [TypeStemIdentifier("Serialized JSON member name in --capabilities output and the search index")]
  public required EndpointKind Kind { get; init; }
  public required IReadOnlyList<ParameterCapability> Parameters { get; init; }
  public required IReadOnlyList<OptionCapability> Options { get; init; }

  public IReadOnlyList<ExampleCapability>? Examples { get; init; }

  [TypeStemIdentifier("Serialized JSON member name in --capabilities output and the search index")]
  public ReturnTypeCapability? ReturnType { get; init; }

  public bool? Destructive { get; init; }

  public bool? LocalOnly { get; init; }

  public bool? OpenWorld { get; init; }

  public string? Title { get; init; }

  public string? Details { get; init; }

  public IReadOnlyList<string>? LiteralWords { get; init; }
}

public sealed class ReturnTypeCapability
{
  public required string Name { get; init; }

  [TypeStemIdentifier("Serialized JSON member name in --capabilities output and the search index")]
  public required ReturnTypeKind Kind { get; init; }
}

[JsonConverter(typeof(ReturnTypeKindConverter))]
public enum ReturnTypeKind
{
  Unit,

  Primitive,

  Json
}

public sealed class ReturnTypeKindConverter : JsonStringEnumConverter<ReturnTypeKind>
{
  public ReturnTypeKindConverter() : base(JsonNamingPolicy.CamelCase) { }
}

[JsonConverter(typeof(EndpointKindConverter))]
public enum EndpointKind
{
  Query,
  Command,
  IdempotentCommand,
  Unspecified
}

public sealed class EndpointKindConverter : JsonStringEnumConverter<EndpointKind>
{
  public EndpointKindConverter() : base(JsonNamingPolicy.CamelCase) { }
}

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

  public JsonElement? Schema { get; init; }
}

public sealed class ExampleCapability
{
  public required string Command { get; init; }
  public string? Description { get; init; }
}
