#!/usr/bin/env -S dotnet --
// ═══════════════════════════════════════════════════════════════════════════════
// ENDPOINT DSL - EXCEPTION HANDLING PIPELINE
// ═══════════════════════════════════════════════════════════════════════════════
//
// Demonstrates consistent exception handling using INuruBehavior.
//
// STRUCTURE:
//   - behaviors/: Exception handling behavior
//   - endpoints/: Various exception scenarios
//
// BEHAVIOR DEMONSTRATED:
//   - ExceptionHandlingBehavior: Catches and categorizes exceptions
//   - Provides user-friendly error messages
//   - Logs detailed error information
// ═══════════════════════════════════════════════════════════════════════════════
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

using PipelineException.Behaviors;
using TimeWarp.Nuru;

NuruApp app = NuruApp.CreateBuilder()
  .AddBehavior(typeof(ExceptionHandlingBehavior))
  .DiscoverEndpoints()
  .Build();

return await app.RunAsync(args);
