#region Purpose
// Attribute that keeps an endpoint in the CLI process so a served app never forwards it to a server.
#endregion

#region Design
// Read from the endpoint class by EndpointExtractor into RouteDefinition.IsLocalOnly. The
// capabilities emitter publishes it as `localOnly` and the JSON-args emitter keeps the route out
// of server forwarding. Not inherited, so each endpoint states its own locality. Locality is
// declared per route because only the author knows whether a handler needs the caller's
// terminal, stdin, or environment.
// Use it for routes that read stdin, prompt, depend on the caller's environment, or manage the server
// itself. Fluent routes use .LocalOnly(). Built-in routes (help, version, capabilities, completion,
// serve, mcp) are always local. The --capabilities catalog carries it as "localOnly": true. Serving is
// AddServeRoute() in package TimeWarp.Nuru.Daemon.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class LocalOnlyAttribute : Attribute;
