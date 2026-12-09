#region Purpose
// Builder configuration calls: configuration sources, service registration, terminal, telemetry.
#endregion

#region Design
// Most methods here are no-op stubs. The source generator reads the call and its lambda at compile
// time and emits the effect into the consumer's assembly, so a method that the DSL interpreter
// does not recognize fails the build with NURU_S999. Logging has one path:
// ConfigureServices(s => s.AddLogging(...)), which ServiceExtractor reads into a static
// LoggerFactory for injected ILogger<T>. The pre-generator UseLogging(ILoggerFactory) and the
// NuruLoggingExtensions (UseConsoleLogging, UseDebugLogging, ConfigureLogging) were removed
// because the interpreter never supported them.
// - AddConfiguration(): sources load in order, later overriding earlier: appsettings.json,
//   appsettings.{Environment}.json, {ApplicationName}.settings.json,
//   {ApplicationName}.settings.{Environment}.json, user secrets (Development/DEBUG builds only;
//   runfiles need #:property UserSecretsId=<guid>), environment variables, command line args.
//   The resulting IConfiguration is injectable into handlers. In ConfigureServices((s, config) =>)
//   config may be null when AddConfiguration was not called.
// - UseTelemetry(): when called the generator emits ActivitySource/Meter, TracerProvider and
//   MeterProvider with OTLP export, command spans and metrics, and a flush when RunAsync completes.
//   When not called none of it is generated, so OpenTelemetry packages stay fully AOT-trimmable.
// - UseMicrosoftDependencyInjection(): default DI is source-generated static instantiation (AOT
//   friendly, fast start) and only handles services with visible parameterless constructors or
//   explicitly registered dependencies. This call switches to a real ServiceProvider at runtime
//   (factory delegates, constructor dependencies, extension registrations such as AddDbContext,
//   internal types from other assemblies) at the cost of slower start (~2-10ms), larger binary and
//   weaker trimming.
// - UseTerminal(): defaults to TimeWarpTerminal.Default; pass a TestTerminal to test REPL/output.
// - UseDirectInvoke(): mediator dispatch is the default so mediator behaviors run in every host;
//   direct invoke skips that pipeline and only applies to endpoints with a nested Handler.
// - UseVerbatimRendererOutput(): IResponseRenderer<T> text is written with Write (no added newline),
//   on stdout for success renderers and stderr for an IResponseRenderer<SharedProblemDetails>, so CLI
//   and MCP hosts emit identical bytes. Output without a renderer still ends with a newline.
// - UseProblemRendererForErrors(): with a problem renderer, a --json-args bind failure or an
//   unconvertible argv value renders as NuruProblems.Invalid (Type Invalid, Status 400) on stderr;
//   otherwise plain "Error: ..." text. Exit code is unchanged. MCP hosts and daemon servers always
//   render bind failures and escaped exceptions through the problem renderer.
#endregion

namespace TimeWarp.Nuru;

public partial class NuruAppBuilder
{
  public virtual NuruAppBuilder AddConfiguration(string[]? args = null)
  {
    return this;
  }

  public virtual NuruAppBuilder ConfigureServices(Action<IServiceCollection> configure)
  {
    return this;
  }

  public virtual NuruAppBuilder ConfigureServices(Action<IServiceCollection, IConfiguration?> configure)
  {
    return this;
  }

  public virtual NuruAppBuilder UseTerminal(ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    Terminal = terminal;
    return this;
  }

  public virtual NuruAppBuilder UseTelemetry()
  {
    return this;
  }

  public virtual NuruAppBuilder UseTelemetry(Action<NuruTelemetryOptions> configure)
  {
    return this;
  }

  public virtual NuruAppBuilder UseMicrosoftDependencyInjection()
  {
    return this;
  }

  public virtual NuruAppBuilder UseDirectInvoke() => this;

  public virtual NuruAppBuilder UseVerbatimRendererOutput() => this;

  public virtual NuruAppBuilder UseProblemRendererForErrors() => this;
}
