#region Purpose
// Message type of a route (CQRS terminology) so AI agents can judge execution safety.
#endregion

#region Design
// The values follow CQRS so a tool that cannot read a handler can still decide whether to confirm and
// whether to retry. The safe reading of an unclassified route is Command (confirm, never auto-retry),
// but surfaces carry that in different ways: CompiledRoute.MessageType defaults to Command; help
// lists the command and its description and renders no message-type marker for any value; the
// capabilities catalog keeps Unspecified as its own EndpointKind so it reports "not yet classified"
// instead of claiming a classification the author never made; and MCP
// tool annotations (NuruMcpToolCatalog.CreateAnnotations) set no readOnly / idempotent hints for it,
// which MCP clients read as their spec defaults (not read-only, not idempotent), the same as Command.
// Query means no state change, so it is safe to run and retry freely. Command changes state and is
// not repeatable, so confirm before running and do not auto-retry. IdempotentCommand changes state but
// is repeatable, so it is safe to retry. Unspecified is treated as Command for safety; authors should
// eventually classify each route. Typical Query names: list, get, status, show, describe. Command:
// create, append, send, delete. IdempotentCommand: set, enable, disable, upsert, update.
#endregion

namespace TimeWarp.Nuru;

public enum MessageType
{
  Unspecified,

  Query,

  Command,

  IdempotentCommand
}
