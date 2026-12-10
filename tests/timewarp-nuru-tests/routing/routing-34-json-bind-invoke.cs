#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the public JSON binder and invoke API (NuruApp.TryBind, InvokeAsync, RenderAsync), with parity against
// --json-args (task 508-003).
#endregion

#region Design
// One app per case keeps the CLI's route selection to the single route under test.
// RunAsync is intercepted only on an app built in the calling method. The interpreter intercepts RunAsync only
// in block-level statements and models one app per method, so the cases are unrolled and the compare helper
// has its own method.
// InvokeAsync runs route execution with empty argv; that must not count as "no arguments".
// TryBind binds with the route's literal words as argv. Handler side effects go to the app's terminal; the
// rendered result goes to its own.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.JsonBindInvoke
{
using System.Text.Json;
using OneOf;
using TimeWarp.Foundation.Types;

[TestTag("Routing")]
public class JsonBindInvokeTests
{
  public enum BindEnv
  {
    Dev,
    Staging,
    Prod
  }

  [ModuleInitializer]
  internal static void Register() => RegisterTests<JsonBindInvokeTests>();

  private static NuruApp ParityApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("jbi-deploy {env}").WithHandler((string env) => $"pos:{env}").AsCommand().Done()
      .Map("jbi-count --count {count:int}").WithHandler((int count) => count * 2).AsQuery().Done()
      .Map("jbi-pick --env {env}").WithHandler((BindEnv env) => $"env:{env}").AsCommand().Done()
      .Map("jbi-docker run --env {e}*").WithHandler((string[] e) => $"e:[{string.Join(",", e)}]").AsCommand().Done()
      .Map("jbi-run {*args}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]").AsCommand().Done()
      .Map("jbi-promote {env} now").WithHandler((string env) => $"promoted:{env}").AsCommand().Done()
      .Map("jbi-git {repo} push").WithHandler((string repo) => $"push:{repo}").AsCommand().Done()
      .Map("jbi-tag {name} --note {note?}").WithHandler((string name, string? note) => $"tag:{name}|note:{note ?? "<null>"}").AsCommand().Done()
      .Map("jbi-flag --force").WithHandler((bool force) => $"force:{force}").AsCommand().Done()
      .Map("jbi-sum --n {n:int}*").WithHandler((int[] n) => n.Sum()).AsQuery().Done()
      .Map("jbi-exec -- {*rest}").WithHandler((string[] rest) => $"rest:[{string.Join(",", rest)}]").AsCommand().Done()
      .Map<JbiShipCommand>()
      .Build();
    return nuruApp;
  }

  public static async Task Should_bind_and_report_like_json_args_for_every_binding_case()
  {

    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("jbi-deploy {env}").WithHandler((string env) => $"pos:{env}").AsCommand().Done()
      .Map("jbi-count --count {count:int}").WithHandler((int count) => count * 2).AsQuery().Done()
      .Map("jbi-pick --env {env}").WithHandler((BindEnv env) => $"env:{env}").AsCommand().Done()
      .Map("jbi-docker run --env {e}*").WithHandler((string[] e) => $"e:[{string.Join(",", e)}]").AsCommand().Done()
      .Map("jbi-run {*args}").WithHandler((string[] args) => $"args:[{string.Join(",", args)}]").AsCommand().Done()
      .Map("jbi-promote {env} now").WithHandler((string env) => $"promoted:{env}").AsCommand().Done()
      .Map("jbi-git {repo} push").WithHandler((string repo) => $"push:{repo}").AsCommand().Done()
      .Map("jbi-tag {name} --note {note?}").WithHandler((string name, string? note) => $"tag:{name}|note:{note ?? "<null>"}").AsCommand().Done()
      .Map("jbi-flag --force").WithHandler((bool force) => $"force:{force}").AsCommand().Done()
      .Map("jbi-sum --n {n:int}*").WithHandler((int[] n) => n.Sum()).AsQuery().Done()
      .Map("jbi-exec -- {*rest}").WithHandler((string[] rest) => $"rest:[{string.Join(",", rest)}]").AsCommand().Done()
      .Map<JbiShipCommand>()
      .Build();

    int cli;
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":"prod"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":"prod"}""", true, "pos:prod");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":"dev","env":"prod"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":"dev","env":"prod"}""", true, "pos:prod");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", "{}"]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", "{}", false, "Missing required value 'env'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":"prod","nope":1}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":"prod","nope":1}""", false, "Unknown key 'nope'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":"prod","Env":"x"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":"prod","Env":"x"}""", false, "Unknown key 'Env'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":5}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":5}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-deploy {env}"), "--json-args", """{"env":null}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-deploy {env}", """{"env":null}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-count --count {count:int}"), "--json-args", """{"count":12}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-count --count {count:int}", """{"count":12}""", true, "24");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-count --count {count:int}"), "--json-args", """{"count":"12"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-count --count {count:int}", """{"count":"12"}""", false, "Expected int");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-count --count {count:int}"), "--json-args", """{"count":1.5}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-count --count {count:int}", """{"count":1.5}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-count --count {count:int}"), "--json-args", """{"count":99999999999}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-count --count {count:int}", """{"count":99999999999}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-count --count {count:int}"), "--json-args", "{}"]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-count --count {count:int}", "{}", false, "Missing required value 'count'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-pick --env {env}"), "--json-args", """{"env":"prod"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-pick --env {env}", """{"env":"prod"}""", true, "env:Prod");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-pick --env {env}"), "--json-args", """{"env":"nope"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-pick --env {env}", """{"env":"nope"}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-docker run --env {e}*"), "--json-args", """{"env":["A","B"]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-docker run --env {e}*", """{"env":["A","B"]}""", true, "e:[A,B]");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-docker run --env {e}*"), "--json-args", "{}"]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-docker run --env {e}*", "{}", false, "Missing required value 'env'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-docker run --env {e}*"), "--json-args", """{"env":"A"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-docker run --env {e}*", """{"env":"A"}""", false, "Expected string array");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-docker run --env {e}*"), "--json-args", """{"env":[1]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-docker run --env {e}*", """{"env":[1]}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-run {*args}"), "--json-args", """{"args":["one","two"]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-run {*args}", """{"args":["one","two"]}""", true, "args:[one,two]");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-run {*args}"), "--json-args", """{"args":"one"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-run {*args}", """{"args":"one"}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-promote {env} now"), "--json-args", """{"env":"prod"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-promote {env} now", """{"env":"prod"}""", true, "promoted:prod");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-promote {env} now"), "--json-args", "{}"]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-promote {env} now", "{}", false, "Missing required value 'env'");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-git {repo} push"), "--json-args", """{"repo":"r1"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-git {repo} push", """{"repo":"r1"}""", true, "push:r1");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-tag {name} --note {note?}"), "--json-args", """{"name":"v1"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-tag {name} --note {note?}", """{"name":"v1"}""", true, "tag:v1|note:<null>");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-tag {name} --note {note?}"), "--json-args", """{"name":"v1","note":null}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-tag {name} --note {note?}", """{"name":"v1","note":null}""", true, "tag:v1|note:<null>");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-tag {name} --note {note?}"), "--json-args", """{"name":"v1","note":"x"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-tag {name} --note {note?}", """{"name":"v1","note":"x"}""", true, "tag:v1|note:x");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-flag --force"), "--json-args", """{"force":true}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-flag --force", """{"force":true}""", true, "force:True");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-flag --force"), "--json-args", "{}"]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-flag --force", "{}", true, "force:False");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-flag --force"), "--json-args", """{"force":"yes"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-flag --force", """{"force":"yes"}""", false, "Expected bool");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-sum --n {n:int}*"), "--json-args", """{"n":[1,2,3]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-sum --n {n:int}*", """{"n":[1,2,3]}""", true, "6");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-sum --n {n:int}*"), "--json-args", """{"n":[1,"2"]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-sum --n {n:int}*", """{"n":[1,"2"]}""", false, "wrong JSON type");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-exec -- {*rest}"), "--json-args", """{"rest":["a","--b"]}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-exec -- {*rest}", """{"rest":["a","--b"]}""", true, "rest:[a,--b]");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-ship"), "--json-args", """{"env":"prod"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-ship", """{"env":"prod"}""", true, "env:prod|title:untitled|retries:3");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-ship"), "--json-args", """{"retries":5,"title":"t"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-ship", """{"retries":5,"title":"t"}""", true, "env:dev|title:t|retries:5");
    testTerminal.ClearOutput();
    cli = await nuruApp.RunAsync([.. LiteralWords("jbi-ship"), "--json-args", """{"retries":"5"}"""]);
    await AssertParity(nuruApp, testTerminal, cli, "jbi-ship", """{"retries":"5"}""", false, "Expected int");
  }

  public static async Task Should_return_a_structured_error_with_the_key()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = ParityApp(testTerminal);

    Bind(nuruApp, "jbi-deploy {env}", """{"env":"prod","nope":1}""").ShouldBe((NuruBindErrorKind.UnknownKey, "nope"));
    Bind(nuruApp, "jbi-count --count {count:int}", """{"count":"12"}""").ShouldBe((NuruBindErrorKind.WrongType, "count"));
    Bind(nuruApp, "jbi-deploy {env}", "{}").ShouldBe((NuruBindErrorKind.MissingValue, "env"));
    Bind(nuruApp, "jbi-deploy", "{}").ShouldBe((NuruBindErrorKind.UnknownRoute, (string?)null));
    Bind(nuruApp, "jbi-deploy {env}", "[1]").ShouldBe((NuruBindErrorKind.NotAnObject, (string?)null));

    await Task.CompletedTask;
  }

  public static async Task Should_treat_a_default_json_element_as_no_arguments()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = ParityApp(testTerminal);

    nuruApp.TryBind("jbi-flag --force", default, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    nuruBoundRequest.Route.ShouldBe("jbi-flag --force");
    (await nuruApp.InvokeAsync(nuruBoundRequest)).ShouldBe("force:False");
  }

  public static async Task Should_return_the_typed_result_without_writing_it()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = ParityApp(testTerminal);

    using JsonDocument jsonDocument = JsonDocument.Parse("""{"count":21}""");
    nuruApp.TryBind("jbi-count --count {count:int}", jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out _).ShouldBeTrue();
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);

    result.ShouldBeOfType<int>();
    result.ShouldBe(42);
    testTerminal.Output.ShouldBeEmpty();

    using TestTerminal renderTestTerminal = new();
    int exitCode = await nuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal);
    exitCode.ShouldBe(0);
    renderTestTerminal.Output.Trim().ShouldBe("42");
  }

  public static async Task Should_bind_on_an_app_that_never_runs()
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .Map("jbi-only {name}").WithHandler((string name) => $"hi:{name}").AsQuery().Done()
      .Build();

    using JsonDocument jsonDocument = JsonDocument.Parse("""{"name":"ada"}""");
    nuruApp.TryBind("jbi-only {name}", jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    (await nuruApp.InvokeAsync(nuruBoundRequest)).ShouldBe("hi:ada");
  }

  public static async Task Should_not_start_the_repl_on_an_app_that_starts_it_when_empty()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(options => options.AutoStartWhenEmpty = true)
      .Map("jbi-repl {name}").WithHandler((string name) => $"repl:{name}").AsQuery().Done()
      .Build();

    using JsonDocument jsonDocument = JsonDocument.Parse("""{"name":"ada"}""");
    nuruApp.TryBind("jbi-repl {name}", jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);

    result.ShouldBe("repl:ada");
    testTerminal.Output.ShouldBeEmpty();
  }

  public static async Task Should_run_nuru_behaviors_around_the_handler()
  {
    JbiTrace.Hits = 0;
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddBehavior(typeof(JbiTraceBehavior))
      .Map("jbi-traced --name {name}").WithHandler((string name) => $"traced:{name}").AsQuery().Done()
      .Build();

    using JsonDocument jsonDocument = JsonDocument.Parse("""{"name":"ada"}""");
    nuruApp.TryBind("jbi-traced --name {name}", jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);

    result.ShouldBe("traced:ada");
    JbiTrace.Hits.ShouldBe(1);
  }

  public static async Task Should_return_the_problem_pair_and_render_it_like_the_cli()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<JbiProblemQuery>()
      .Build();

    using JsonDocument jsonDocument = JsonDocument.Parse("""{"fail":true}""");
    nuruApp.TryBind("jbi-problem", jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);

    result.ShouldBeOfType<OneOf<string, SharedProblemDetails>>();
    ((OneOf<string, SharedProblemDetails>)result).IsT1.ShouldBeTrue();
    testTerminal.ErrorOutput.ShouldBeEmpty();

    using TestTerminal renderTestTerminal = new();
    int exitCode = await nuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal);
    exitCode.ShouldBe(17);
    renderTestTerminal.ErrorContains("https://example.test/jbi Bad input").ShouldBeTrue();
    renderTestTerminal.ErrorContains("too small").ShouldBeTrue();
  }

  public static async Task Should_render_a_complex_result_as_json()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("jbi-list").WithHandler(() => new List<string> { "a", "b" }).AsQuery().Done()
      .Build();

    nuruApp.TryBind("jbi-list", default, out NuruBoundRequest? nuruBoundRequest, out _).ShouldBeTrue();
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);
    result.ShouldBeOfType<List<string>>();

    using TestTerminal renderTestTerminal = new();
    await nuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal);
    renderTestTerminal.OutputContains("\"a\"").ShouldBeTrue();
    renderTestTerminal.OutputContains("\"b\"").ShouldBeTrue();
  }

  public static async Task Should_reject_a_request_bound_by_another_app()
  {
    using TestTerminal testTerminal = new();
    NuruApp firstNuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("jbi-first").WithHandler(() => "first").AsQuery().Done()
      .Build();
    NuruApp secondNuruApp = SecondApp(testTerminal);

    firstNuruApp.TryBind("jbi-first", default, out NuruBoundRequest? nuruBoundRequest, out _).ShouldBeTrue();
    secondNuruApp.TryBind("jbi-first", default, out _, out NuruBindError? nuruBindError).ShouldBeFalse();
    nuruBindError.NuruBindErrorKind.ShouldBe(NuruBindErrorKind.UnknownRoute);

    await Should.ThrowAsync<ArgumentException>(() => secondNuruApp.InvokeAsync(nuruBoundRequest));
  }

  private static NuruApp SecondApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("jbi-second").WithHandler(() => "second").AsQuery().Done()
      .Build();
    return nuruApp;
  }

  private static (NuruBindErrorKind Kind, string? Key) Bind(NuruApp nuruApp, string pattern, string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    nuruApp.TryBind(pattern, jsonDocument.RootElement, out _, out NuruBindError? nuruBindError).ShouldBeFalse();
    return (nuruBindError.NuruBindErrorKind, nuruBindError.Key);
  }

  private static string[] LiteralWords(string pattern) =>
    [.. pattern.Split(' ').Where(w => !w.StartsWith('{') && !(w.StartsWith('-') && w != "--"))];

  private static async Task AssertParity(NuruApp nuruApp, TestTerminal testTerminal, int cliExitCode, string pattern, string json, bool bound, string expect)
  {
    (bool Ok, string Text) cli = cliExitCode == 0 ? (true, testTerminal.Output) : (false, testTerminal.ErrorOutput.Trim());
    (bool Ok, string Text) api = await ViaPublicApi(nuruApp, testTerminal, pattern, json);

    cli.Ok.ShouldBe(bound, $"--json-args {pattern} {json}: {cli.Text}");
    api.Ok.ShouldBe(bound, $"TryBind {pattern} {json}: {api.Text}");
    api.Text.ShouldBe(cli.Text, $"{pattern} {json}");
    api.Text.ShouldContain(expect, Case.Sensitive, $"{pattern} {json}");
  }

  private static async Task<(bool Ok, string Text)> ViaPublicApi(NuruApp nuruApp, TestTerminal testTerminal, string pattern, string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    if (!nuruApp.TryBind(pattern, jsonDocument.RootElement, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError))
      return (false, nuruBindError.Message);

    testTerminal.ClearOutput();
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);
    using TestTerminal renderTestTerminal = new();
    int exitCode = await nuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal);
    exitCode.ShouldBe(0);
    return (true, testTerminal.Output + renderTestTerminal.Output);
  }
}

public static class JbiTrace
{
  public static int Hits { get; set; }
}

public sealed class JbiTraceBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(behaviorContext);
    ArgumentNullException.ThrowIfNull(proceed);
    if (behaviorContext.CommandName == "jbi-traced --name {name}")
      JbiTrace.Hits++;

    await proceed();
  }
}

[NuruRoute("jbi-ship")]
public sealed class JbiShipCommand : ICommand<Unit>
{
  [Option("env", Description = "Target environment")]
  public string Env { get; set; } = "dev";

  [Option("title", Description = "Display title")]
  public string Title { get; set; } = "untitled";

  [Option("retries", Description = "Retry count")]
  public int Retries { get; set; } = 3;

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<JbiShipCommand, Unit>
  {
    public async ValueTask<Unit> Handle(JbiShipCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      cancellationToken.ThrowIfCancellationRequested();
      await terminal.WriteLineAsync($"env:{command.Env}|title:{command.Title}|retries:{command.Retries}").ConfigureAwait(false);
      return default;
    }
  }
}

[NuruRoute("jbi-problem")]
public sealed class JbiProblemQuery : IQuery<OneOf<string, SharedProblemDetails>>
{
  [Option("fail", Description = "Return a problem")]
  public bool Fail { get; set; }

  public sealed class Handler : IRequestHandler<JbiProblemQuery, OneOf<string, SharedProblemDetails>>
  {
    public ValueTask<OneOf<string, SharedProblemDetails>> Handle(JbiProblemQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      if (query.Fail)
      {
        OneOf<string, SharedProblemDetails> problem = new SharedProblemDetails
        {
          Type = "https://example.test/jbi",
          Title = "Bad input",
          Status = 17,
          Detail = "too small"
        };
        return ValueTask.FromResult(problem);
      }

      OneOf<string, SharedProblemDetails> ok = "problem:ok";
      return ValueTask.FromResult(ok);
    }
  }
}
}
