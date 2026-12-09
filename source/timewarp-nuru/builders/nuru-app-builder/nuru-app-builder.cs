#region Purpose
// Core of the fluent builder that every Nuru app starts from: name, description, help options,
// behaviors, and Build().
#endregion

#region Design
// Build() returns a NuruApp carrying only runtime state the builder really holds (terminal, REPL
// options, completion registry callback). Everything else is read by the source generator at
// compile time. NuruApp.LoggerFactory is not set here: generated code sets it for UseTelemetry
// logging, and AddLogging in ConfigureServices uses a generated static factory.
// - AddBehavior(): behaviors are singletons called in registration order; the generator extracts
//   them at compile time and emits the pipeline wrapping into the interceptor.
// - WithName / WithDescription: no-ops at runtime; the generator extracts the values.
// - ConfigureHelp(): the lambda runs at runtime on HelpOptions and is also extracted at compile time
//   to apply filters when emitting help listings.
// - Services: not populated and always throws; register with ConfigureServices, and call
//   UseMicrosoftDependencyInjection first for a runtime container.
// - CompletionRegistryConfiguration: set by EnableCompletion(), invoked by generated code at app
//   initialization.
// - Build(): the DSL is parsed at compile time and RunAsync() is intercepted.
#endregion

namespace TimeWarp.Nuru;

public partial class NuruAppBuilder
{
  private protected IConfiguration? Configuration;
  private protected HelpOptions HelpOptions = new();
  private protected ReplOptions? ReplOptions;
  private protected ITerminal? Terminal;

  internal Action<CompletionSourceRegistry>? CompletionRegistryConfiguration { get; set; }

  [Obsolete("Use ConfigureServices(Action<IServiceCollection>) to register services. For a runtime Microsoft.Extensions.DependencyInjection container, call UseMicrosoftDependencyInjection() before ConfigureServices.")]
  [TypeStemIdentifier("Obsolete guard that keeps the Microsoft.Extensions.Hosting builder name so callers are sent to ConfigureServices")]
#pragma warning disable CA1822 // Instance API; the getter never reads builder state because the collection is not populated.
  public IServiceCollection Services =>
    throw new InvalidOperationException(
      "The Services collection is not available on NuruAppBuilder. Use ConfigureServices(...) to register services. For a runtime Microsoft.Extensions.DependencyInjection container, call UseMicrosoftDependencyInjection() before ConfigureServices.");
#pragma warning restore CA1822

  public virtual NuruAppBuilder AddBehavior(Type behaviorType)
  {
    _ = behaviorType;
    return this;
  }

  public virtual NuruAppBuilder WithName(string name)
  {
    _ = name;
    return this;
  }

  public virtual NuruAppBuilder WithDescription(string description)
  {
    _ = description;
    return this;
  }

  public virtual NuruAppBuilder ConfigureHelp(Action<HelpOptions> configure)
  {
    ArgumentNullException.ThrowIfNull(configure);
    configure(HelpOptions);
    return this;
  }

  public NuruApp Build()
  {
    return new NuruApp(Terminal)
    {
      ReplOptions = ReplOptions,
      CompletionRegistryConfiguration = CompletionRegistryConfiguration
    };
  }
}
