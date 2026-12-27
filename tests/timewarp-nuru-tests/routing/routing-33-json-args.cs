#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:package TimeWarp.Amuru

#region Purpose
// Pins --json-args: argv peel, route selection, and reflection-free binding of handler arguments from JSON.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{
[TestTag("Routing")]
public class JsonArgsTests
{
  public enum Env
  {
    Dev,
    Staging,
    Prod
  }

  [ModuleInitializer]
  internal static void Register() => RegisterTests<JsonArgsTests>();

  public static async Task Should_scan_the_same_options_with_and_without_json_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ship {destination} --tag,-t {tag}* --verbose,-v")
        .WithHandler((string[] tag, bool verbose, string destination) => $"[{string.Join(",", tag)}]|{verbose}|{destination}")
        .AsCommand()
        .Done()
      .Build();

    (string[] Args, string? Expected)[] cases =
    [
      (["ship", "--tag", "a", "b", "prod"], "[a,b]|False|prod"),
      (["ship", "-t=a", "--tag", "b", "c", "-v", "--verbose", "prod"], "[a,b,c]|True|prod"),
      (["ship", "--tag=", "-t", "b", "--", "-prod"], "[,b]|False|-prod"),
      (["ship", "--tag", "a", "b", "--verbos"], null),
      (["ship", "prod", "--tag", "a", "-t", "--verbose"], null)
    ];

    foreach ((string[] args, string? expected) in cases)
    {
      foreach (string[] invocation in new string[][] { args, [.. args, "--json-args", "{}"] })
      {
        testTerminal.Clear();
        int exitCode = await nuruApp.RunAsync(invocation);
        if (expected is null)
        {
          exitCode.ShouldNotBe(0);
        }
        else
        {
          exitCode.ShouldBe(0);
          testTerminal.OutputContains(expected).ShouldBeTrue();
        }
      }
    }

    testTerminal.Clear();
    int typo = await nuruApp.RunAsync(["ship", "--tag", "a", "b", "--verbos", "--json-args", """{"destination":"prod"}"""]);
    typo.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--verbos'. Did you mean '--verbose'?").ShouldBeTrue();

    testTerminal.Clear();
    int jsonDestination = await nuruApp.RunAsync(["ship", "--tag", "a", "b", "--json-args", """{"destination":"prod","tag":["ignored"]}"""]);
    jsonDestination.ShouldBe(0);
    testTerminal.OutputContains("[a,b]|False|prod").ShouldBeTrue();
  }

  public static async Task Should_keep_todays_matcher_without_json_args()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"opt:{env}")
        .AsCommand()
        .Done()
      .Build();

    int positional = await nuruApp.RunAsync(["deploy", "prod"]);
    positional.ShouldBe(0);
    testTerminal.OutputContains("pos:prod").ShouldBeTrue();

    testTerminal.Clear();
    int option = await nuruApp.RunAsync(["deploy", "--env", "prod"]);
    option.ShouldBe(0);
    testTerminal.OutputContains("opt:prod").ShouldBeTrue();
  }

  public static async Task Should_let_argv_override_json_and_fill_absent_keys()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env} --title {title}")
        .WithHandler((string env, string title) => $"env:{env}|title:{title}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "staging", "--json-args", """{"env":"prod","title":"from-json"}"""]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("env:staging|title:from-json").ShouldBeTrue();
  }

  public static async Task Should_let_the_last_duplicate_json_key_win()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"dev","env":"prod"}"""]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("pos:prod").ShouldBeTrue();
  }

  public static async Task Should_match_a_route_only_because_the_required_positional_is_in_json()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();

    int missing = await nuruApp.RunAsync(["deploy"]);
    missing.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();

    testTerminal.Clear();
    int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"prod"}"""]);
    exitCode.ShouldBe(0);
    testTerminal.OutputContains("pos:prod").ShouldBeTrue();
  }

  public static async Task Should_exit_1_for_an_unknown_key_and_name_the_pattern()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"prod","nope":1}"""]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Unknown key 'nope'").ShouldBeTrue();
    testTerminal.ErrorContains("deploy {env}").ShouldBeTrue();
    testTerminal.ErrorContains("Known names:").ShouldBeTrue();
    testTerminal.OutputContains("Unknown command").ShouldBeFalse();
  }

  public static async Task Should_exit_1_when_a_json_value_has_the_wrong_type()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --count {count:int}")
        .WithHandler((int count) => $"count:{count}")
        .AsCommand()
        .Done()
      .Build();

    int mismatch = await nuruApp.RunAsync(["deploy", "--json-args", """{"count":"12"}"""]);
    mismatch.ShouldBe(1);
    testTerminal.ErrorContains("wrong JSON type").ShouldBeTrue();
    testTerminal.ErrorContains("count").ShouldBeTrue();

    testTerminal.Clear();
    int ok = await nuruApp.RunAsync(["deploy", "--json-args", """{"count":12}"""]);
    ok.ShouldBe(0);
    testTerminal.OutputContains("count:12").ShouldBeTrue();
  }

  public static async Task Should_bind_an_enum_from_json_and_reject_an_unknown_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --env {env}")
        .WithHandler((Env env) => $"env:{env}")
        .AsCommand()
        .Done()
      .Build();

    int ok = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"prod"}"""]);
    ok.ShouldBe(0);
    testTerminal.OutputContains("env:Prod").ShouldBeTrue();

    testTerminal.Clear();
    int bad = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"nope"}"""]);
    bad.ShouldBe(1);
    testTerminal.ErrorContains("wrong JSON type").ShouldBeTrue();
  }

  public static async Task Should_replace_a_repeated_option_from_json_when_argv_also_supplies_it()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("docker run --env {e}*")
        .WithHandler((string[] e) => $"e:[{string.Join(",", e)}]")
        .AsCommand()
        .Done()
      .Build();

    int fromJson = await nuruApp.RunAsync(["docker", "run", "--json-args", """{"env":["A","B"]}"""]);
    fromJson.ShouldBe(0);
    testTerminal.OutputContains("e:[A,B]").ShouldBeTrue();

    testTerminal.Clear();
    int replaced = await nuruApp.RunAsync(["docker", "run", "--env", "C", "--json-args", """{"env":["A","B"]}"""]);
    replaced.ShouldBe(0);
    testTerminal.OutputContains("e:[C]").ShouldBeTrue();
  }

  public static async Task Should_bind_a_catch_all_from_a_json_array()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("run {*args}")
        .WithHandler((string[] args) => $"args:[{string.Join(",", args)}]")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["run", "--json-args", """{"args":["one","two"]}"""]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("args:[one,two]").ShouldBeTrue();
  }

  public static async Task Should_read_json_from_an_at_file_and_reject_a_uri()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();
    string path = Path.Combine(Path.GetTempPath(), "nuru-json-args-478.json");
    await File.WriteAllTextAsync(path, """{"env":"prod"}""");
    try
    {
      int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", "@" + path]);
      exitCode.ShouldBe(0);
      testTerminal.OutputContains("pos:prod").ShouldBeTrue();
    }
    finally
    {
      File.Delete(path);
    }

    testTerminal.Clear();
    int uri = await nuruApp.RunAsync(["deploy", "--json-args", "@https://example.com/args.json"]);
    uri.ShouldBe(1);
    testTerminal.ErrorContains("does not accept URIs").ShouldBeTrue();
  }

  public static async Task Should_reject_attached_long_options_and_preserve_slash_paths()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();
    int equals = await nuruApp.RunAsync(["deploy", "--json-args={}"]);
    equals.ShouldBe(1);
    testTerminal.ErrorContains("must be a separate token").ShouldBeTrue();

    testTerminal.Clear();
    int colon = await nuruApp.RunAsync(["deploy", "--json-args:{}"]);
    colon.ShouldBe(1);
    testTerminal.ErrorContains("must be a separate token").ShouldBeTrue();

    testTerminal.Clear();
    int slashEquals = await nuruApp.RunAsync(["deploy", "/json-args={}"]);
    slashEquals.ShouldBe(0);
    testTerminal.OutputContains("pos:/json-args={}").ShouldBeTrue();

    testTerminal.Clear();
    int slashColon = await nuruApp.RunAsync(["deploy", "/json-args:{}"]);
    slashColon.ShouldBe(0);
    testTerminal.OutputContains("pos:/json-args:{}").ShouldBeTrue();
  }

  public static async Task Should_list_both_patterns_when_literal_counts_tie()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Map("deploy --env {env}")
        .WithHandler((string env) => $"opt:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", """{"env":"prod"}"""]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("matches more than one route").ShouldBeTrue();
    testTerminal.ErrorContains("deploy {env}").ShouldBeTrue();
    testTerminal.ErrorContains("deploy --env {env}").ShouldBeTrue();
  }

  public static async Task Should_treat_help_as_the_json_value_when_it_is_the_next_token()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--json-args", "--help"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("must be -, @path, or a JSON object").ShouldBeTrue();
    testTerminal.OutputContains("--json-args").ShouldBeFalse();
  }

  public static async Task Should_show_a_root_help_row_and_a_per_route_line()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .Build();

    int root = await nuruApp.RunAsync(["--help"]);
    root.ShouldBe(0);
    testTerminal.OutputContains("--json-args").ShouldBeTrue("root help missing --json-args");
    testTerminal.OutputContains("Bind arguments").ShouldBeTrue("root help missing description");

    testTerminal.Clear();
    int route = await nuruApp.RunAsync(["deploy", "--help"]);
    route.ShouldBe(0);
    testTerminal.OutputContains("Values may come from --json-args.").ShouldBeTrue("per-route help missing json-args line");
  }

  public static async Task Should_reject_stdin_json_args_inside_the_repl_and_allow_a_quoted_object()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("deploy --json-args -");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueKeys("deploy --json-args '{\"env\":\"prod\"}'");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy {env}")
        .WithHandler((string env) => $"pos:{env}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions => replOptions.EnableColors = false)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorContains("not available in the REPL").ShouldBeTrue();
    testTerminal.OutputContains("pos:prod").ShouldBeTrue();
  }
}
}
