#!/usr/bin/env -S dotnet --
// ═══════════════════════════════════════════════════════════════════════════════
// ENDPOINT DSL - SYNTAX EXAMPLES
// ═══════════════════════════════════════════════════════════════════════════════
// This project demonstrates all route pattern syntax using the Endpoint DSL.
//
// DSL: Endpoint (class-based with [NuruRoute], [Parameter], [Option] attributes)
//
// This file serves as a syntax reference and must compile successfully.
// ═══════════════════════════════════════════════════════════════════════════════
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

using TimeWarp.Nuru;

NuruApp app = NuruApp.CreateBuilder()
  .DiscoverEndpoints()
  .Build();

return await app.RunAsync(args);
