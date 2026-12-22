#!/usr/bin/env -S dotnet --

#region Purpose
// Dev CLI command for TimeWarp.Nuru development workflow: CI/CD orchestration, build, test,
// format, release and self-install. Run as a runfile or as the AOT binary in ./bin.
#endregion

#region Design
// UseTelemetry is on so a CI job or a ganda walk that shells out to dev
// exports one command span. The OTLP endpoint stays unset here: a non-literal
// OtlpEndpoint is ignored, and an unset OTEL_EXPORTER_OTLP_ENDPOINT exports
// nothing. ServiceName is the literal timewarp-nuru-dev. OTEL_SERVICE_NAME
// overrides it. IncomingTraceContext restores TRACEPARENT before RunAsync
// because TelemetryBehavior parents its span to Activity.Current. Export follows
// OTEL_EXPORTER_OTLP_ENDPOINT; TRACEPARENT and TRACESTATE join a parent process's trace.
// Bootstrap: dotnet run tools/dev-cli/dev.cs -- self-install, then direnv allow. A fresh clone
// can check its setup first with: dotnet run tools/dev-cli/dev.cs doctor. Use dev --help or
// dev --capabilities for the command list. Commands are endpoints discovered by
// DiscoverEndpoints; services use TimeWarp.Amuru for cross-platform shell work.
#endregion

NuruApp nuruApp = NuruApp.CreateBuilder()
  .WithName("dev")
  .WithDescription("Development CLI for timewarp-nuru")
  .UseTelemetry(nuruTelemetryOptions => nuruTelemetryOptions.ServiceName = "timewarp-nuru-dev")
  .ConfigureServices(serviceCollection =>
  {
    serviceCollection.AddSingleton<IRepoCleanService, RepoCleanService>();
    serviceCollection.AddSingleton<NuGetVersionService>();
    serviceCollection.AddSingleton<IRepoConfigService, RepoConfigService>();
    serviceCollection.AddSingleton<IPackableProjectService, PackableProjectService>();
  })
  .DiscoverEndpoints()
  .Build();

using IDisposable? incomingTraceDisposable = IncomingTraceContext.Restore();
return await nuruApp.RunAsync(args);
