#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Regression tests for the REPL and completion low-severity sweep: history load and save, template filters,
// handler exceptions.
#endregion

#region Design
// Handler methods are internal rather than private so the source-generated interceptor can reference the
// method group.
// History Load replaces existing entries rather than appending, and Save merges with entries written by
// another REPL instance instead of clobbering them.
// Completion template filters tokenize via the AST, not a naive split. Only the ':' directive line is
// stripped; a standalone number is a valid candidate.
// The REPL must survive an unexpected command exception such as TimeoutException (not just Argument or
// InvalidOperation). It once propagated out of RunAsync so the next command never ran.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.LowSevSweep
{

[TestTag("REPL")]
[TestTag("Completion")]
[TestTag("LowSevSweep")]
public class LowSevSweepTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<LowSevSweepTests>();

  private static string TempHistoryPath() =>
    Path.Combine(Path.GetTempPath(), $"nuru-454-030-{Guid.NewGuid():N}.txt");

  internal static string ThrowBoom() => throw new TimeoutException("kaboom");

  public static async Task Load_twice_does_not_duplicate_entries()
  {
    string path = TempHistoryPath();
    try
    {
      await File.WriteAllLinesAsync(path, ["cmd-a", "cmd-b"]);

      using TestTerminal testTerminal = new();
      ReplOptions replOptions = new() { HistoryFilePath = path, PersistHistory = true };
      ReplHistory replHistory = new(replOptions, testTerminal);

      replHistory.Load();
      replHistory.Load();

      replHistory.Count.ShouldBe(2, "a second Load must not duplicate the loaded entries");
    }
    finally
    {
      if (File.Exists(path)) File.Delete(path);
    }
  }

  public static async Task Save_merges_a_concurrent_writers_entries()
  {
    string path = TempHistoryPath();
    try
    {
      using TestTerminal testTerminal = new();
      ReplOptions replOptions = new() { HistoryFilePath = path, PersistHistory = true };
      ReplHistory replHistory = new(replOptions, testTerminal);
      replHistory.Add("mine-1");
      replHistory.Add("mine-2");

      await File.WriteAllLinesAsync(path, ["other-1", "other-2"]);

      replHistory.Save();

      string[] saved = await File.ReadAllLinesAsync(path);
      saved.ShouldContain("other-1");
      saved.ShouldContain("other-2");
      saved.ShouldContain("mine-1");
      saved.ShouldContain("mine-2");
    }
    finally
    {
      if (File.Exists(path)) File.Delete(path);
    }
  }

  public static async Task Pwsh_template_tokenizes_via_ast_not_space_split()
  {
    string script = DynamicCompletionScriptGenerator.GeneratePowerShell("myapp");

    script.ShouldContain("CommandElements");
    script.Contains("-split ' '").ShouldBeFalse("must not space-split the command line (breaks quoted args)");
    script.Contains("$words -join ' '").ShouldBeFalse("must not naively re-join args into one unquoted string");

    await Task.CompletedTask;
  }

  public static async Task Completion_filters_do_not_drop_numeric_candidates()
  {
    string pwsh = DynamicCompletionScriptGenerator.GeneratePowerShell("myapp");
    string fish = DynamicCompletionScriptGenerator.GenerateFish("myapp");
    string zsh = DynamicCompletionScriptGenerator.GenerateZsh("myapp");

    pwsh.Contains("^\\d+$").ShouldBeFalse("pwsh must not skip standalone-number completion candidates");
    fish.Contains("^0$").ShouldBeFalse("fish must not drop the '0' completion candidate");
    fish.ShouldContain("string match -q -r '^:'");
    zsh.Contains("^[0-9]+$").ShouldBeFalse("zsh must not strip a trailing bare numeric line (M37)");

    await Task.CompletedTask;
  }

  public static async Task Repl_survives_unexpected_handler_exception()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("boom");
    testTerminal.QueueLine("ok");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("boom")
        .WithHandler(ThrowBoom)
        .AsCommand()
        .Done()
      .Map("ok")
        .WithHandler(() => "OK-RAN")
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.ContinueOnError = true;
        replOptions.PersistHistory = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("OK-RAN")
      .ShouldBeTrue("REPL must catch an unexpected handler exception and continue to the next command");
  }
}

}
