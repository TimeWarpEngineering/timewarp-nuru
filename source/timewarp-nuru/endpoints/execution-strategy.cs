#region Purpose
// Enum naming how an endpoint executes (command/handler pattern versus delegate).
#endregion

#region Design
// - Command runs through the command/handler pattern with a nested Handler class; Delegate runs a
//   direct delegate; Invalid means neither CommandType nor Handler is set.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): ExecutionStrategy has no references anywhere in source, tests or
//     generators, yet it is a public enum. Is it a leftover from the pre-generator endpoint model
//     that can be removed, or is it reserved public API with a planned consumer?
#endregion

namespace TimeWarp.Nuru;

public enum ExecutionStrategy
{
  Command,
  Delegate,
  Invalid
}
