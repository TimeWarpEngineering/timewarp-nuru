#!/usr/bin/env -S dotnet --
// ═══════════════════════════════════════════════════════════════════════════════
// ENDPOINT DISCOVERY - BASIC EXAMPLE
// ═══════════════════════════════════════════════════════════════════════════════
//
// This sample demonstrates endpoints with discovery:
// - Use DiscoverEndpoints() to enable discovery of [NuruRoute] classes
// - Parameters and options defined via [Parameter] and [Option] attributes
// - Grouped routes via [NuruRouteGroup] on base classes
// - Route aliases via [NuruRouteAlias]
//
// HOW IT WORKS:
//   DiscoverEndpoints() tells the source generator to include [NuruRoute] classes in
//   the generated route matching, handler invocation and help code.
//
// ENDPOINTS (see messages/ folder):
//   - GreetQuery           - Simple parameter example
//   - DeployCommand        - Parameters and options example
//   - DefaultQuery         - Empty pattern (default route) example
//   - GoodbyeCommand       - Route aliases example
//   - DockerGroupBase      - Route group base class
//   - DockerRunCommand     - Grouped endpoint example
//   - DockerBuildCommand   - Grouped endpoint example
//   - ExecCommand          - Catch-all parameter example
//
// DSL: Endpoint (auto-discovery with [NuruRoute] classes)
// ═══════════════════════════════════════════════════════════════════════════════

#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

using TimeWarp.Nuru;

// DiscoverEndpoints() enables automatic discovery of [NuruRoute] classes
// No external packages needed - TimeWarp.Nuru provides ICommand<T>, IQuery<T>, handlers, and Unit
NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .Build();

return await app.RunAsync(args);
