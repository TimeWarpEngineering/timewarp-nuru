#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:property PublishDir=../../../artifacts/

// ============================================================================
// FLUENT DSL - Shell Tab Completion
// ============================================================================
// This runfile demonstrates shell tab completion with Fluent DSL.
//
// DSL: Fluent API with .EnableCompletion()
//
// Usage:
//   1. Run with --help:           dotnet run fluent-completion.cs -- --help
//   2. Interactive REPL:          dotnet run fluent-completion.cs -- -i
//   3. Generate shell completion: dotnet run fluent-completion.cs -- --generate-completion bash
//   4. Test __complete callback:  dotnet run fluent-completion.cs -- __complete 1 deploy
//
// ============================================================================

using TimeWarp.Nuru;

NuruApp app = NuruApp.CreateBuilder()
  .Map("deploy {env} --version {tag}")
    .WithHandler((string env, string tag) =>
    {
      Console.WriteLine($"Deploying version {tag} to {env}");
    })
    .WithDescription("Deploy a version to an environment")
    .AsCommand()
    .Done()

  .Map("list-environments")
    .WithHandler(() =>
    {
      Console.WriteLine("Available Environments:");
      Console.WriteLine("  - production");
      Console.WriteLine("  - staging");
      Console.WriteLine("  - development");
      Console.WriteLine("  - qa");
      Console.WriteLine("  - demo");
    })
    .WithDescription("List all available environments")
    .AsQuery()
    .Done()

  .Map("list-tags")
    .WithHandler(() =>
    {
      Console.WriteLine("Available Tags:");
      Console.WriteLine("  - v2.1.0");
      Console.WriteLine("  - v2.0.5");
      Console.WriteLine("  - v2.0.4");
      Console.WriteLine("  - v1.9.12");
      Console.WriteLine("  - latest");
    })
    .WithDescription("List all available tags")
    .AsQuery()
    .Done()

  .Map("status")
    .WithHandler(() => Console.WriteLine("System Status: OK"))
    .WithDescription("Check system status")
    .AsQuery()
    .Done()

  .EnableCompletion(configure: registry =>
  {
    // Register custom completion sources for dynamic completions
    registry.RegisterForParameter("env", new EnvironmentCompletionSource());
    registry.RegisterForParameter("tag", new TagCompletionSource());
  })

  .AddRepl()  // Enable interactive mode with -i flag

  .Build();

return await app.RunAsync(args);

// ============================================================================
// Custom Completion Sources
// ============================================================================

public class EnvironmentCompletionSource : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    return GetEnvironments().Select(e => new CompletionCandidate(
      Value: e,
      Description: GetEnvironmentDescription(e),
      CompletionType: CompletionType.Parameter
    ));
  }

  public static string[] GetEnvironments() =>
  [
    "production",
    "staging",
    "development",
    "qa",
    "demo"
  ];

  private static string GetEnvironmentDescription(string e) => e switch
  {
    "production" => "Production environment",
    "staging" => "Staging environment",
    "development" => "Development environment",
    "qa" => "QA environment",
    "demo" => "Demo environment",
    _ => e
  };
}

public class TagCompletionSource : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext)
  {
    return GetTags().Select(t => new CompletionCandidate(
      Value: t,
      Description: GetTagDescription(t),
      CompletionType: CompletionType.Parameter
    ));
  }

  public static string[] GetTags() =>
  [
    "v2.1.0",
    "v2.0.5",
    "v2.0.4",
    "v1.9.12",
    "latest"
  ];

  private static string GetTagDescription(string t) => t switch
  {
    "latest" => "Latest stable release",
    "v2.1.0" => "Current release",
    "v2.0.5" => "Previous release",
    _ => $"Release {t}"
  };
}
