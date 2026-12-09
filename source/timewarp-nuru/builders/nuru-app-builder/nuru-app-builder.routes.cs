#region Purpose
// Partial of NuruAppBuilder holding the route-registration and REPL/feature-enabling methods.
#endregion

#region Design
// Map, Map<TEndpoint>, DiscoverEndpoints, WithGroupPrefix and AddTypeConverter are no-op stubs:
// NuruGenerator (DslInterpreter) reads their call sites at compile time and emits the matching
// code, so no routes are registered at runtime. That is what keeps routing AOT-compatible.
// Map<TEndpoint> is the explicit form; unfiltered DiscoverEndpoints() takes every [NuruRoute]
// endpoint in the compilation (see NURU_A003 for why that matters when several apps share one).
// AddRepl is both: the generator also extracts its options lambda, while the runtime stores the
// ReplOptions the built app carries.
// - AddRepl(): enables REPL mode, started with -i or --interactive. AddRepl(configure) sets prompt,
//   welcome message, colors and similar via ReplOptions.
// - DiscoverEndpoints(): without it (or Map<TEndpoint>) no [NuruRoute] endpoints are included, only
//   fluent routes. The overload taking group types includes only endpoints belonging to those
//   groups, for subset CLI editions.
// - WithGroupPrefix(): prefixes of nested groups combine ("admin" + "config" -> "admin config").
// - AddTypeConverter(): retained for API compatibility; custom converters are detected by the
//   generator through attributes or DSL analysis.
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): Map(Func<NestedCompiledRouteBuilder<...>, ...>) is documented as
//     extracted at compile time, but the interpreter's "Map" case requires a string pattern
//     (DispatchMap throws without one). Is the lambda overload supported by the generator?
#endregion

namespace TimeWarp.Nuru;

public partial class NuruAppBuilder
{
  public virtual NuruAppBuilder AddRepl()
  {
    ReplOptions ??= new ReplOptions();
    return this;
  }

  public virtual NuruAppBuilder AddRepl(Action<ReplOptions> configureOptions)
  {
    ArgumentNullException.ThrowIfNull(configureOptions);
    ReplOptions replOptions = new();
    configureOptions(replOptions);
    ReplOptions = replOptions;
    return this;
  }

  [Obsolete("Use AddRepl() or AddRepl(Action<ReplOptions>) instead.")]
  public virtual NuruAppBuilder AddReplOptions(Action<ReplOptions>? configureOptions = null)
  {
    ReplOptions replOptions = new();
    configureOptions?.Invoke(replOptions);
    ReplOptions = replOptions;
    return this;
  }

  public virtual EndpointBuilder<NuruAppBuilder> Map(string pattern)
  {
    _ = pattern;
    return new EndpointBuilder<NuruAppBuilder>(this);
  }

  public virtual EndpointBuilder<NuruAppBuilder> Map(
    Func<NestedCompiledRouteBuilder<EndpointBuilder<NuruAppBuilder>>, EndpointBuilder<NuruAppBuilder>> configureRoute)
  {
    _ = configureRoute;
    return new EndpointBuilder<NuruAppBuilder>(this);
  }

  public virtual NuruAppBuilder AddTypeConverter(IRouteTypeConverter routeTypeConverter)
  {
    _ = routeTypeConverter;
    return this;
  }

  public virtual GroupBuilder<NuruAppBuilder> WithGroupPrefix(string prefix)
  {
    _ = prefix;
    return new GroupBuilder<NuruAppBuilder>(this);
  }

  public virtual NuruAppBuilder DiscoverEndpoints()
  {
    return this;
  }

  public virtual NuruAppBuilder DiscoverEndpoints(params Type[] groupTypes)
  {
    _ = groupTypes;
    return this;
  }

  public virtual NuruAppBuilder Map<TEndpoint>() where TEndpoint : class
  {
    return this;
  }

}
