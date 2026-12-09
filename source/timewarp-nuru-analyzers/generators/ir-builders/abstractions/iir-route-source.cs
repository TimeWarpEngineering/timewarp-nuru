#region Purpose
// Marker interface for IR builders that can create routes and nested groups.
#endregion

#region Design
// Implemented by both IrAppBuilder (top-level) and IrGroupBuilder (nested).
// Enables unified dispatch in DslInterpreter for Map() and WithGroupPrefix() calls.
// - Map handles segment extraction and prefix accumulation, so a route inside a group has the group prefix
//   prepended.
#endregion

namespace TimeWarp.Nuru.Generators;

public interface IIrRouteSource
{
  IIrRouteBuilder Map(string pattern);

  IIrGroupBuilder WithGroupPrefix(string prefix);
}
