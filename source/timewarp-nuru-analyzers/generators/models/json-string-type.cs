#region Purpose
// A type inside a JSON member whose own converter writes a string, so its schema node publishes as a string.
#endregion

#region Design
// - `JsonSchemaExporter` cannot see what a custom converter writes, so it publishes such a node with no type.
//   A type with its own `[JsonConverter]` that implements `IParsable<TSelf>` (typed IDs) is written as a
//   string, so the catalog schema publishes it as `{"type":"string"}`.
// - `TypeName` is fully qualified with `global::` and has no nullable `?`.
// - `IsUuid` is true when the type wraps a Guid (a public `Guid Value` property); the schema then adds
//   `"format":"uuid"`.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record JsonStringType(string TypeName, bool IsUuid);
