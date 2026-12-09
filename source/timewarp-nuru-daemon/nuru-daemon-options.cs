#region Purpose
// Options shared by the serve route and the forwarding client of a served Nuru app.
#endregion

#region Design
// Server and client read one instance so they always agree on the socket. The default socket is per
// build of the app, so two builds of one app never talk to each other's server and a
// rebuilt app does not claim an older server; a fixed SocketPath deliberately opts out of that.
// Relative paths resolve under the socket directory, never the current directory, so a call and the
// server it starts reach the same file. The environment variable sits between SocketPath and the
// default so tests and side-by-side builds can isolate servers without code changes. Clone is
// internal so a host's instance cannot be mutated by the server it configured. IdleTimeout zero never
// stops the server. ExclusiveCalls runs one call at a time, but ping and stop never wait.
// ServeArguments is how the launcher starts the built-in serve route.
#endregion

namespace TimeWarp.Nuru.Daemon;

public sealed class NuruDaemonOptions
{
  public static readonly TimeSpan DefaultIdleTimeout = TimeSpan.FromMinutes(10);

  public static readonly TimeSpan DefaultStartTimeout = TimeSpan.FromSeconds(30);

  public const string SocketPathEnvironmentVariable = "NURU_DAEMON_SOCKET";

  public string? SocketPath { get; set; }

  public TimeSpan IdleTimeout { get; set; } = DefaultIdleTimeout;

  public bool AutoStart { get; set; }

  public TimeSpan StartTimeout { get; set; } = DefaultStartTimeout;

  public bool ExclusiveCalls { get; set; }

  public IReadOnlyList<string> ServeArguments { get; set; } = ["serve"];

  public string ResolveSocketPath(NuruApp nuruApp)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    if (!string.IsNullOrEmpty(SocketPath))
      return Resolve(SocketPath);

    string? fromEnvironment = Environment.GetEnvironmentVariable(SocketPathEnvironmentVariable);
    if (!string.IsNullOrEmpty(fromEnvironment))
      return Resolve(fromEnvironment);

    return NuruDaemonPaths.GetDefaultSocketPath(nuruApp.CapabilitiesResponse.Name, NuruDaemonPaths.GetBuildId(nuruApp));
  }

  internal bool UsesDefaultSocket =>
    string.IsNullOrEmpty(SocketPath) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(SocketPathEnvironmentVariable));

  private static string Resolve(string path) =>
    Path.IsPathFullyQualified(path) ? Path.GetFullPath(path) : Path.GetFullPath(path, NuruDaemonPaths.GetDefaultSocketDirectory());

  internal NuruDaemonOptions Clone() => new()
  {
    SocketPath = SocketPath,
    IdleTimeout = IdleTimeout,
    AutoStart = AutoStart,
    StartTimeout = StartTimeout,
    ExclusiveCalls = ExclusiveCalls,
    ServeArguments = [.. ServeArguments]
  };
}
