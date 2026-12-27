#!/usr/bin/env -S dotnet --
// ═══════════════════════════════════════════════════════════════════════════════
// HELLO WORLD - LAMBDA HANDLER PATTERN (Fluent DSL)
// ═══════════════════════════════════════════════════════════════════════════════
// Simplest approach using inline lambda expressions.
// Best for: Quick scripts, simple commands, minimal boilerplate
// DSL: Fluent API (Map().WithHandler().AsQuery().Done())
// ═══════════════════════════════════════════════════════════════════════════════
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

using TimeWarp.Nuru;

NuruApp app = NuruApp.CreateBuilder()
  .Map("")
    .WithHandler(() => "Hello World")
    .AsQuery()
    .Done()
  .Build();

return await app.RunAsync(args);
