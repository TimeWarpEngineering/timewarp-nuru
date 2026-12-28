#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins CLI binding errors rendered through the problem renderer after UseProblemRendererForErrors() (task
// 508-018).
#endregion

#region Design
// Each Build() is its own app and RunAsync is intercepted only beside its builder, so the tests use
// ExecuteAsync.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.ProblemErrors
{
using TimeWarp.Contracts;
using TimeWarp.Foundation.Types;

[TestTag("Routing")]
public class ProblemErrorsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ProblemErrorsTests>();

  private static string Outline(SharedProblemDetails sharedProblemDetails) =>
    $"error={sharedProblemDetails.Type}\nerrorMessage={sharedProblemDetails.Detail}\nkind={(sharedProblemDetails.Extensions.TryGetValue(NuruProblems.KindExtension, out object? kind) ? kind : "")}";

  private static NuruApp CreateApp(TestTerminal testTerminal, bool optIn)
  {
    NuruApp nuruApp = optIn ? CreateOptedInApp(testTerminal) : CreateDefaultApp(testTerminal);
    nuruApp.ProblemRenderer = (_, sharedProblemDetails) => Outline(sharedProblemDetails);
    return nuruApp;
  }

  private static NuruApp CreateOptedInApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseProblemRendererForErrors()
      .Map("pe-delay {ms:int}").WithHandler((int ms) => $"ms:{ms}").AsCommand().Done()
      .Map("pe-greet {name}").WithHandler((string name) => $"hi {name}").AsQuery().Done()
      .Map<PeJsonRequiredQuery>()
      .Build();
    return nuruApp;
  }

  private static NuruApp CreateDefaultApp(TestTerminal testTerminal)
  {
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("pe-delay {ms:int}").WithHandler((int ms) => $"ms:{ms}").AsCommand().Done()
      .Map("pe-greet {name}").WithHandler((string name) => $"hi {name}").AsQuery().Done()
      .Build();
    return nuruApp;
  }

  public static async Task Should_map_a_bind_error_to_an_invalid_problem()
  {
    NuruBindError nuruBindError = new(NuruBindErrorKind.MissingValue, "name", "Error: Missing required value 'name' for 'pe-greet {name}'.");

    SharedProblemDetails sharedProblemDetails = NuruProblems.FromBindError(nuruBindError);

    sharedProblemDetails.Type.ShouldBe(NuruProblems.InvalidType);
    sharedProblemDetails.Status.ShouldBe(400);
    sharedProblemDetails.Detail.ShouldBe("Missing required value 'name' for 'pe-greet {name}'.");
    sharedProblemDetails.Extensions[NuruProblems.KindExtension].ShouldBe("MissingValue");
    sharedProblemDetails.Extensions[NuruProblems.KeyExtension].ShouldBe("name");

    SharedProblemDetails faultedSharedProblemDetails = NuruProblems.FromException(new InvalidOperationException("boom"));
    faultedSharedProblemDetails.Type.ShouldBe(NuruProblems.FaultedType);
    faultedSharedProblemDetails.Status.ShouldBe(500);
    faultedSharedProblemDetails.Detail.ShouldBe("boom");
    await Task.CompletedTask;
  }

  public static async Task Should_render_an_argv_conversion_error_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);
    nuruApp.ProblemRendererForErrors.ShouldBeTrue();

    int exitCode = await nuruApp.ExecuteAsync(["pe-delay", "abc"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("error=Invalid");
    testTerminal.ErrorOutput.ShouldContain("errorMessage=Invalid value 'abc' for parameter 'ms'");
    testTerminal.ErrorOutput.ShouldContain("kind=InvalidValue");
    testTerminal.Output.ShouldNotContain("Error:");
  }

  public static async Task Should_render_a_json_args_bind_failure_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);

    int exitCode = await nuruApp.ExecuteAsync(["pe-greet", "--json-args", """{"name":"Ada","nope":1}"""]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("error=Invalid");
    testTerminal.ErrorOutput.ShouldContain("errorMessage=Unknown key 'nope'");
    testTerminal.ErrorOutput.ShouldContain("kind=UnknownKey");
    testTerminal.ErrorOutput.ShouldNotContain("Error: Unknown key");
  }

  public static async Task Should_render_a_json_args_input_error_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);

    int exitCode = await nuruApp.ExecuteAsync(["pe-greet", "--json-args", "[1]"]);

    exitCode.ShouldNotBe(0);
    testTerminal.ErrorOutput.ShouldContain("error=Invalid");
    testTerminal.ErrorOutput.ShouldContain("errorMessage=--json-args value must be -, @path, or a JSON object.");
  }

  public static async Task Should_render_argv_errors_for_a_json_member_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);

    int argv = await nuruApp.ExecuteAsync(["pe-jsonreq", "--Body", "nope"]);
    argv.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("error=Invalid");
    testTerminal.ErrorOutput.ShouldContain("errorMessage=--Body is JSON. Pass it with --json-args.");
    testTerminal.ErrorOutput.ShouldContain("kind=InvalidValue");
    testTerminal.ErrorOutput.ShouldNotContain("Error: --Body");

    testTerminal.Clear();
    int missing = await nuruApp.ExecuteAsync(["pe-jsonreq"]);
    missing.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("error=Invalid");
    testTerminal.ErrorOutput.ShouldContain("errorMessage=pass --Body via --json-args.");
    testTerminal.ErrorOutput.ShouldContain("kind=MissingValue");
    testTerminal.ErrorOutput.ShouldNotContain("Error: pass");
  }

  public static async Task Should_render_an_argument_error_with_its_kind()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);

    nuruApp.WriteArgumentError("Error: Missing value for option '--file'. Expected: FileInfo", NuruBindErrorKind.MissingValue, "--file");

    testTerminal.ErrorOutput.ShouldContain("errorMessage=Missing value for option '--file'. Expected: FileInfo");
    testTerminal.ErrorOutput.ShouldContain("kind=MissingValue");
    testTerminal.Output.ShouldNotContain("Error:");
    await Task.CompletedTask;
  }

  public static async Task Should_keep_plain_errors_without_the_opt_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: false);
    nuruApp.ProblemRendererForErrors.ShouldBeFalse();

    int argv = await nuruApp.ExecuteAsync(["pe-delay", "abc"]);
    argv.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("Error: Invalid value 'abc' for parameter 'ms'");
    testTerminal.Output.ShouldNotContain("Error:");
    testTerminal.ErrorOutput.ShouldNotContain("error=Invalid");

    testTerminal.Clear();
    int json = await nuruApp.ExecuteAsync(["pe-greet", "--json-args", """{"name":"Ada","nope":1}"""]);
    json.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("Error: Unknown key 'nope'");
    testTerminal.ErrorOutput.ShouldNotContain("error=Invalid");
  }

  public static async Task Should_keep_plain_errors_without_a_problem_renderer()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = CreateApp(testTerminal, optIn: true);
    nuruApp.ProblemRenderer = null;

    nuruApp.TryRenderProblem(NuruProblems.Invalid("Error: x"), out string? text).ShouldBeFalse();
    text.ShouldBeNull();

    int exitCode = await nuruApp.ExecuteAsync(["pe-delay", "abc"]);
    exitCode.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldContain("Error: Invalid value 'abc' for parameter 'ms'");
    testTerminal.Output.ShouldNotContain("Error:");
  }
}

public sealed class PeBody
{
  public string Name { get; set; } = "";
}

[Operation("pe-jsonreq")]
public sealed class PeJsonRequiredQuery : IQuery<string>
{
  [TypeStemIdentifier("JSON member name of the operation body that the test sends")]
  public required PeBody Body { get; set; }

  public sealed class Handler : IRequestHandler<PeJsonRequiredQuery, string>
  {
    public ValueTask<string> Handle(PeJsonRequiredQuery query, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(query);
      _ = cancellationToken;
      return ValueTask.FromResult("body:" + query.Body.Name);
    }
  }
}
}
