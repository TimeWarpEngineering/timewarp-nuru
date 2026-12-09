#region Purpose
// Generator model for an AddServeRoute() call, which emits the built-in serve route and route forwarding.
#endregion

#region Design
// - `SocketPath` null means the per-user default socket.
// - `IdleTimeoutSeconds` is the time without a call before the server stops; 0 means it never stops.
// - `AutoStart` makes a call with no running server start one and forward to it.
// - `ExclusiveCalls` makes the server run one call at a time.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record ServeRouteModel(
  string? SocketPath,
  int IdleTimeoutSeconds,
  bool AutoStart,
  bool ExclusiveCalls = false);
