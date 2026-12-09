#region Purpose
// Generator model for one usage example declared via [NuruRouteExample] or .WithExample().
#endregion

#region Design
// - `Command` is the invocation verbatim as typed after the executable name (e.g. `deploy prod --dry-run`).
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ExampleDefinition(
  string Command,
  string? Description);
