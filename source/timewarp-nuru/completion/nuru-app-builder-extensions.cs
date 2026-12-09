#region Purpose
// Extension methods that enable shell completion on NuruAppBuilder and its endpoint builders.
#endregion

#region Design
// EnableCompletion has two halves. The generator recognizes the call (DispatchEnableCompletion)
// and emits the completion routes and provider. The configure callback is a runtime delegate: it
// is stored on the builder and replayed by the generated code through ConfigureCompletionRegistry
// so user-registered completion sources populate the built app's registry.
// The EndpointBuilder overloads exist so EnableCompletion can follow Map(...) without an explicit
// Done().
// - EnableCompletion registers __complete {index:int} {*words}, --generate-completion {shell},
//   --install-completion {shell?} and the --dry-run form of it.
// - The application name defaults to the detected executable name at run time.
// - The configure callback registers sources by parameter name or by type (see CompletionSourceRegistry).
#endregion

#region Open Questions
// Q1 (2026-11-14, claude): the appName parameter is discarded ("will be used by source generator")
//     and DispatchEnableCompletion ignores arguments; generated scripts take the name at runtime.
//     Is appName meant to be honored, or should the parameter be removed or marked obsolete?
#endregion

namespace TimeWarp.Nuru;

public static class NuruAppBuilderCompletionExtensions
{
  public static TBuilder EnableCompletion<TBuilder>(
    this EndpointBuilder<TBuilder> endpointBuilder,
    string? appName = null,
    Action<CompletionSourceRegistry>? configure = null)
    where TBuilder : NuruAppBuilder
  {
    ArgumentNullException.ThrowIfNull(endpointBuilder);
    return endpointBuilder.Builder.EnableCompletion(appName, configure);
  }

  public static NuruAppBuilder EnableCompletion(
    this EndpointBuilder endpointBuilder,
    string? appName = null,
    Action<CompletionSourceRegistry>? configure = null)
  {
    ArgumentNullException.ThrowIfNull(endpointBuilder);
    return endpointBuilder.Builder.EnableCompletion(appName, configure);
  }

  public static TBuilder EnableCompletion<TBuilder>(
    this TBuilder builder,
    string? appName = null,
    Action<CompletionSourceRegistry>? configure = null)
    where TBuilder : NuruAppBuilder
  {
    ArgumentNullException.ThrowIfNull(builder);

    if (configure is not null)
    {
      builder.CompletionRegistryConfiguration = configure;
    }

    _ = appName;

    return builder;
  }
}
