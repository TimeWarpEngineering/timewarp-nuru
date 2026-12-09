#region Purpose
// Value-equatable precomputed enum information so the emit stage can handle enum parameters.
#endregion

#region Design
// - The record holds only value types (names), never the live Roslyn `Compilation`, so the emit model
//   compares equal while the enum shape is unchanged and the emit stage stays cached across edits.
// - `MetadataTypeName` is the lookup key emitters use: the fully qualified display name without the
//   `global::` prefix or a trailing `?`, so a nested enum is keyed `NS.Outer.Inner`, not `NS.Outer+Inner`.
// - `MemberNamesEquatableArray` are in declaration order.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record EnumInfo(
  string MetadataTypeName,
  EquatableArray<string> MemberNamesEquatableArray);
