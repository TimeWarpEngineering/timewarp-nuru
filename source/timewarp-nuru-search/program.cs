#region Purpose
// Entry point of the search tool: wires logging, the search index and capabilities client, and discovers
// endpoints.
#endregion

#region Design
// Warnings and errors go to stderr (StandardErrorLoggerProvider) so stdout stays results-only.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .ConfigureServices(services =>
  {
    services.AddLogging(builder => builder
      .SetMinimumLevel(LogLevel.Warning)
      .AddProvider(new StandardErrorLoggerProvider()));
    services.AddSingleton<SearchIndex>();
    services.AddSingleton<CapabilitiesClient>();
  })
  .DiscoverEndpoints()
  .Build();

await nuruApp.RunAsync(args).ConfigureAwait(false);
