#region Purpose
// Entry point of the search tool: wires logging, the search index and capabilities client, and discovers
// endpoints.
#endregion

#region Design
// Warnings and errors go to stderr (StandardErrorLoggerProvider) so stdout stays results-only.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddLogging(loggingBuilder => loggingBuilder
      .SetMinimumLevel(LogLevel.Warning)
      .AddProvider(new StandardErrorLoggerProvider()));
    serviceCollection.AddSingleton<SearchIndex>();
    serviceCollection.AddSingleton<CapabilitiesClient>();
  })
  .DiscoverEndpoints()
  .Build();

return await nuruApp.RunAsync(args).ConfigureAwait(false);
