#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that TryGetParameterInfo finds the parameter at the cursor rather than only the first, matches
// command prefixes on a token boundary, and resolves user and keyword types for RegisterForType.
#endregion

#region Design
// - The cursor selects the parameter slot: the second parameter of "app copy from-a <TAB>", the first of
//   "app move <TAB>", and the catch-all slot for "app pack <TAB>" and "app pack a.txt <TAB>".
// - "app github <TAB>" must not resolve to the route for git's {repo}; command prefixes match on a token boundary.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Completion.ParameterInfo
{

[TestTag("Completion")]
public class CompletionParameterInfoTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CompletionParameterInfoTests>();

  public static async Task Complete_should_use_source_for_second_parameter()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("copy {source} {dest}").WithHandler((string source, string dest) => $"{source}->{dest}").AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
      {
        completionSourceRegistry.RegisterForParameter("source", new FixedSource("from-a", "from-b"));
        completionSourceRegistry.RegisterForParameter("dest", new FixedSource("to-a", "to-b"));
      })
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "3", "app", "copy", "from-a"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("to-a").ShouldBeTrue();
    testTerminal.OutputContains("to-b").ShouldBeTrue();
    testTerminal.OutputContains("from-b").ShouldBeFalse();
  }

  public static async Task Complete_should_use_source_for_first_parameter_of_two()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("move {source} {dest}").WithHandler((string source, string dest) => $"{source}->{dest}").AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
      {
        completionSourceRegistry.RegisterForParameter("source", new FixedSource("from-a", "from-b"));
        completionSourceRegistry.RegisterForParameter("dest", new FixedSource("to-a", "to-b"));
      })
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "2", "app", "move"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("from-a").ShouldBeTrue();
    testTerminal.OutputContains("to-a").ShouldBeFalse();
  }

  public static async Task Complete_should_not_treat_git_as_prefix_of_github()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("git {repo}").WithHandler((string repo) => repo).AsCommand().Done()
      .Map("github {user}").WithHandler((string user) => user).AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
        completionSourceRegistry.RegisterForParameter("repo", new FixedSource("repo-one", "repo-two")))
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "2", "app", "github"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("repo-one").ShouldBeFalse();
    testTerminal.OutputContains("repo-two").ShouldBeFalse();
  }

  public static async Task Complete_should_resolve_registered_user_type()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ship {shipTarget:ShipTarget}").WithHandler((ShipTarget shipTarget) => shipTarget.ToString()).AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
        completionSourceRegistry.RegisterForType(typeof(ShipTarget), new FixedSource("custom-alpha", "custom-beta", "unrelated")))
      .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
      .Build();

    testTerminal.QueueKeys("ship C");
    testTerminal.QueueKey(ConsoleKey.Tab);
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueLine("exit");
    await nuruApp.RunReplAsync();
    testTerminal.OutputContains("unrelated").ShouldBeFalse();
    testTerminal.OutputContains("custom-alpha").ShouldBeTrue();
    testTerminal.OutputContains("custom-beta").ShouldBeTrue();

    testTerminal.ClearOutput();
    int exitCode = await nuruApp.RunAsync(["__complete", "2", "app", "ship"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("custom-alpha").ShouldBeTrue();
    testTerminal.OutputContains("custom-beta").ShouldBeTrue();
  }

  public static async Task Complete_should_resolve_registered_keyword_type()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("pause {ms:int}").WithHandler((int ms) => ms).AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
        completionSourceRegistry.RegisterForType(typeof(int), new FixedSource("100", "250")))
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "2", "app", "pause"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("100").ShouldBeTrue();
    testTerminal.OutputContains("250").ShouldBeTrue();
  }

  public static async Task Complete_should_resolve_registered_type_for_catch_all()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("pack {*files}").WithHandler((string[] files) => files.Length).AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
        completionSourceRegistry.RegisterForType(typeof(string[]), new FixedSource("a.txt", "b.txt")))
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "2", "app", "pack"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("a.txt").ShouldBeTrue();
    testTerminal.OutputContains("b.txt").ShouldBeTrue();
  }

  public static async Task Complete_should_resolve_catch_all_type_past_the_first_word()
  {
    using TestTerminal testTerminal = new();

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("pack {*files}").WithHandler((string[] files) => files.Length).AsCommand().Done()
      .EnableCompletion(configure: completionSourceRegistry =>
        completionSourceRegistry.RegisterForType(typeof(string[]), new FixedSource("a.txt", "b.txt")))
      .Build();

    int exitCode = await nuruApp.RunAsync(["__complete", "3", "app", "pack", "a.txt"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("a.txt").ShouldBeTrue();
    testTerminal.OutputContains("b.txt").ShouldBeTrue();
  }
}

public enum ShipTarget
{
  Alpha,
  Beta
}

sealed class FixedSource(params string[] values) : ICompletionSource
{
  public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext) =>
    values.Select(v => new CompletionCandidate(Value: v, Description: null, CompletionType: CompletionType.Parameter));
}

}
