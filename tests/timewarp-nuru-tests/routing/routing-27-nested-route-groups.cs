#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for GitHub issue #160: nested [NuruRouteGroup] inheritance must concatenate every prefix in
// the chain.
#endregion

#region Design
// ═══════════════════════════════════════════════════════════════════════════════
// REGRESSION TEST: GitHub Issue #160
// ═══════════════════════════════════════════════════════════════════════════════
//
// PURPOSE: Verify nested [NuruRouteGroup] inheritance correctly concatenates
// all prefixes from the full inheritance chain.
//
// BUG DESCRIPTION:
// When using nested [NuruRouteGroup] attributes through class inheritance,
// only the immediate parent's prefix was applied, not the full chain.
//
// Example:
//   [NuruRouteGroup("ccc1-demo")] class Ccc1DemoGroup { }
//   [NuruRouteGroup("queue")] class QueueGroup : Ccc1DemoGroup { }
//   [NuruRoute("peek")] class PeekEndpoint : QueueGroup { }
//
// Expected: "ccc1-demo queue peek"
// Actual (bug): "queue peek"
//
// ROOT CAUSE:
// ExtractGroupPrefix in endpoint-extractor.cs only checked the immediate
// BaseType for [NuruRouteGroup], not the full inheritance chain.
//
// ═══════════════════════════════════════════════════════════════════════════════
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.Issue160
{

[TestTag("Routing")]
[TestTag("Issue160")]
public class NestedRouteGroupTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<NestedRouteGroupTests>();

  public static async Task Should_concatenate_two_level_nested_group_prefixes()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue160TwoLevelCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue160-level1", "two-level-action"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Two-level action executed").ShouldBeTrue();
  }

  public static async Task Should_concatenate_three_level_nested_group_prefixes()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue160PeekCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue160-ccc1-demo", "queue", "peek"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Peeking at queue").ShouldBeTrue();
  }

  public static async Task Should_concatenate_four_level_nested_group_prefixes()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue160UploadCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue160-cloud", "azure", "storage", "upload", "myfile.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Uploading: myfile.txt").ShouldBeTrue();
  }

  public static async Task Should_skip_ancestors_without_route_group_attribute()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<Issue160MixedCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["issue160-root", "mixed-action"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("Mixed inheritance action executed").ShouldBeTrue();
  }
}

[NuruRouteGroup("issue160-level1")]
public abstract class Issue160Level1Group;

[NuruRoute("two-level-action", Description = "Two-level nested command")]
public sealed class Issue160TwoLevelCommand : Issue160Level1Group, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue160TwoLevelCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue160TwoLevelCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync("Two-level action executed").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("issue160-ccc1-demo")]
public abstract class Issue160Ccc1DemoGroup;

[NuruRouteGroup("queue")]
public abstract class Issue160QueueGroup : Issue160Ccc1DemoGroup;

[NuruRoute("peek", Description = "Peek at the queue")]
public sealed class Issue160PeekCommand : Issue160QueueGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue160PeekCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue160PeekCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync("Peeking at queue").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("issue160-cloud")]
public abstract class Issue160CloudGroup;

[NuruRouteGroup("azure")]
public abstract class Issue160AzureGroup : Issue160CloudGroup;

[NuruRouteGroup("storage")]
public abstract class Issue160StorageGroup : Issue160AzureGroup;

[NuruRoute("upload", Description = "Upload a file")]
public sealed class Issue160UploadCommand : Issue160StorageGroup, ICommand<Unit>
{
  [Parameter(Description = "File to upload")]
  public string File { get; set; } = string.Empty;

  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue160UploadCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue160UploadCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync($"Uploading: {command.File}").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRouteGroup("issue160-root")]
public abstract class Issue160RootGroup;

public abstract class Issue160MiddleNoGroup : Issue160RootGroup;

[NuruRoute("mixed-action", Description = "Mixed inheritance command")]
public sealed class Issue160MixedCommand : Issue160MiddleNoGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<Issue160MixedCommand, Unit>
  {
    public async ValueTask<Unit> Handle(Issue160MixedCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      await terminal.WriteLineAsync("Mixed inheritance action executed").ConfigureAwait(false);
      return default;
    }
  }
}

}
