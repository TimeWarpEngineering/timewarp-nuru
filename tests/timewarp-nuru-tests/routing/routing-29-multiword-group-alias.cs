#!/usr/bin/env -S dotnet --

#region Purpose
// Regression test for kanban 454-028 item 5: multi-word group alias index math must replace the whole group
// prefix.
#endregion

#region Design
// ═══════════════════════════════════════════════════════════════════════════════
// REGRESSION TEST: kanban 454-028 item #5 — multi-word group alias index math
// ═══════════════════════════════════════════════════════════════════════════════
//
// BUG: ExtractAndCombineAliases split the joined FullPrefix into WORDS and indexed it
// with GroupPrefixIndex, which is a GROUP index. For a multi-word group prefix like
// [NuruRouteGroup("t028git t028remote")] with alias "t028gr", the alias replaced only the
// first WORD -> "t028gr t028remote show" instead of replacing the whole group prefix ->
// "t028gr show".
//
// FIX: replace at the GROUP level via GroupInfo.GroupPrefixes, so the alias swaps the
// group's entire (possibly multi-word) prefix.
// ═══════════════════════════════════════════════════════════════════════════════
// A group alias replaces the entire multi-word group prefix. Regression guard: a partially substituted form
// (alias plus the second prefix word) must not resolve.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.MultiWordGroupAlias
{

[TestTag("Routing")]
public class MultiWordGroupAliasTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<MultiWordGroupAliasTests>();

  public static async Task Should_rank_an_alias_by_its_own_words_and_show_its_help()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("remote branch inspect {name}").WithAlias("rb").WithHandler((string name) => $"branch:{name}").WithDescription("Inspect a branch").AsQuery().Done()
      .Map("rb list").WithHandler(() => "all branches").AsQuery().Done()
      .Build();

    (await nuruApp.RunAsync(["rb", "list"])).ShouldBe(0);
    testTerminal.OutputContains("all branches").ShouldBeTrue();
    (await nuruApp.RunAsync(["rb", "--help"])).ShouldBe(0);
    testTerminal.OutputContains("Inspect a branch").ShouldBeTrue();
    (await nuruApp.RunAsync(["rb", "--json-args", """{"name":"main"}"""])).ShouldBe(0);
    testTerminal.OutputContains("branch:main").ShouldBeTrue();
  }

  public static async Task Should_match_via_full_multiword_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T028ShowCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t028git", "t028remote", "show"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("remote shown").ShouldBeTrue();
  }

  public static async Task Should_match_via_alias_replacing_whole_group_prefix()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T028ShowCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t028gr", "show"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("remote shown").ShouldBeTrue();
  }

  public static async Task Should_not_match_buggy_partial_word_alias()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T028ShowCommand>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t028gr", "t028remote", "show"]);

    exitCode.ShouldNotBe(0);
  }
}

[NuruRouteGroup("t028git t028remote")]
[NuruRouteAlias("t028gr")]
public abstract class T028GitRemoteGroup;

[NuruRoute("show", Description = "Show remote")]
public sealed class T028ShowCommand : T028GitRemoteGroup, ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal) : IRequestHandler<T028ShowCommand, Unit>
  {
    public async ValueTask<Unit> Handle(T028ShowCommand command, CancellationToken cancellationToken)
    {
      await terminal.WriteLineAsync("remote shown").ConfigureAwait(false);
      return default;
    }
  }
}

}
