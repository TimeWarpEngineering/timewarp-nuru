#!/usr/bin/env -S dotnet --

#region Purpose
// Pins verbatim renderer output (UseVerbatimRendererOutput) and IResponseRenderer<SharedProblemDetails>
// (task 508-011).
#endregion

#region Design
// The problem renderers take a constructor argument, so the generator never picks them as the one visible
// renderer. They reach an app only through its own ConfigureServices, so other apps in the CI multi-mode
// compilation keep the default problem lines.
// A constructor dependency keeps the renderer from being the visible parameterless renderer for every problem
// pair in the compilation.
// Runtime DI copies the registration lambda into generated code, so the names in it are fully qualified.
// One renderer output ends without a newline so a CLI newline would show up in the output.
#endregion

#pragma warning disable CA1062 // Handlers trust the mediator request instance

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Auto.RendererOutput
{
#if !JARIBU_MULTI
using Microsoft.Extensions.DependencyInjection;
#endif
using OneOf;
using TimeWarp.Contracts;
using TimeWarp.Foundation.Types;

[TestTag("Auto")]
public class OperationRendererOutputTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<OperationRendererOutputTests>();

  public static async Task Should_add_a_newline_after_renderer_text_by_default()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<T511VerbatimQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511verbatim"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.ShouldStartWith(T511TextRenderer.Text);
    testTerminal.Output.ShouldEndWith("\n");
  }

  public static async Task Should_write_renderer_text_verbatim_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .Map<T511VerbatimQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511verbatim"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.ShouldBe(T511TextRenderer.Text);
  }

  public static async Task Should_write_renderer_text_verbatim_on_the_json_args_path()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .Map<T511VerbatimQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511verbatim", "--json-args", "{}"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.ShouldBe(T511TextRenderer.Text);
  }

  public static async Task Should_render_verbatim_through_render_async()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .Map<T511VerbatimQuery>()
      .Build();

    nuruApp.TryBind("t511verbatim", default, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError).ShouldBeTrue(nuruBindError?.Message);
    object? result = await nuruApp.InvokeAsync(nuruBoundRequest);
    using TestTerminal renderTestTerminal = new();
    int exitCode = await nuruApp.RenderAsync(nuruBoundRequest, result, renderTestTerminal);

    exitCode.ShouldBe(0);
    renderTestTerminal.Output.ShouldBe(T511TextRenderer.Text);
  }

  public static async Task Should_keep_the_output_strategy_newline_in_verbatim_mode()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .Map<T511PlainQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511plain"]);

    exitCode.ShouldBe(0);
    testTerminal.Output.ShouldStartWith("plain");
    testTerminal.Output.ShouldEndWith("\n");
  }

  public static async Task Should_write_a_registered_problem_renderer_to_stderr_and_keep_the_status()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .ConfigureServices(static services =>
      {
        services.AddSingleton<T511ProblemPrefix>();
        services.AddSingleton<IResponseRenderer<SharedProblemDetails>, T511ProblemRenderer>();
      })
      .Map<T511ProblemQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511problem"]);

    exitCode.ShouldBe(17);
    testTerminal.ErrorOutput.ShouldStartWith("error=Bad input status=17");
    testTerminal.ErrorOutput.ShouldEndWith("\n");
    testTerminal.ErrorContains("https://example.test/t511").ShouldBeFalse();
    testTerminal.Output.ShouldBeEmpty();
  }

  public static async Task Should_write_a_problem_renderer_verbatim_when_opted_in()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .ConfigureServices(static services =>
      {
        services.AddSingleton<T511ProblemPrefix>();
        services.AddSingleton<IResponseRenderer<SharedProblemDetails>, T511ProblemRenderer>();
      })
      .Map<T511ProblemQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511problem"]);

    exitCode.ShouldBe(17);
    testTerminal.ErrorOutput.ShouldBe("error=Bad input status=17");
  }

  public static async Task Should_exit_1_with_a_problem_renderer_when_the_status_is_out_of_range()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .ConfigureServices(static services =>
      {
        services.AddSingleton<T511ProblemPrefix>();
        services.AddSingleton<IResponseRenderer<SharedProblemDetails>, T511ProblemRenderer>();
      })
      .Map<T511BadStatusQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511badstatus"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorOutput.ShouldStartWith("error=Too big status=999");
  }

  public static async Task Should_use_a_runtime_di_problem_renderer()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseMicrosoftDependencyInjection()
      .UseVerbatimRendererOutput()
      .ConfigureServices(static services =>
      {
        global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<global::TimeWarp.Nuru.Tests.Auto.RendererOutput.T511ProblemPrefix>(services);
        global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<global::TimeWarp.Contracts.IResponseRenderer<global::TimeWarp.Foundation.Types.SharedProblemDetails>, global::TimeWarp.Nuru.Tests.Auto.RendererOutput.T511ProblemRenderer>(services);
      })
      .Map<T511ProblemQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511problem"]);

    exitCode.ShouldBe(17);
    testTerminal.ErrorOutput.ShouldBe("error=Bad input status=17");
  }

  public static async Task Should_keep_the_default_problem_lines_without_a_problem_renderer()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .UseVerbatimRendererOutput()
      .Map<T511ProblemQuery>()
      .Build();

    int exitCode = await nuruApp.RunAsync(["t511problem"]);

    exitCode.ShouldBe(17);
    string[] lines = testTerminal.ErrorOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
    lines.ShouldBe(["https://example.test/t511 Bad input", "too small"]);
  }
}

public sealed class T511VerbatimValue
{
  public string Text { get; set; } = "";
}

public sealed class T511TextRenderer : IResponseRenderer<T511VerbatimValue>
{
  public const string Text = "line one\nline two";

  public string Render(T511VerbatimValue response) => response.Text;
}

[Operation("t511verbatim")]
public sealed class T511VerbatimQuery : IQuery<T511VerbatimValue>
{
  public sealed class Handler : IRequestHandler<T511VerbatimQuery, T511VerbatimValue>
  {
    public ValueTask<T511VerbatimValue> Handle(T511VerbatimQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      return ValueTask.FromResult(new T511VerbatimValue { Text = T511TextRenderer.Text });
    }
  }
}

[Operation("t511plain")]
public sealed class T511PlainQuery : IQuery<string>
{
  public sealed class Handler : IRequestHandler<T511PlainQuery, string>
  {
    public ValueTask<string> Handle(T511PlainQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      return ValueTask.FromResult("plain");
    }
  }
}

public sealed class T511ProblemPrefix
{
  public string Value { get; } = "error=";
}

public sealed class T511ProblemRenderer : IResponseRenderer<SharedProblemDetails>
{
  private readonly T511ProblemPrefix T511ProblemPrefix;

  public T511ProblemRenderer(T511ProblemPrefix t511ProblemPrefix)
  {
    T511ProblemPrefix = t511ProblemPrefix;
  }

  public string Render(SharedProblemDetails response) =>
    $"{T511ProblemPrefix.Value}{response.Title} status={response.Status}";
}

[Operation("t511problem")]
public sealed class T511ProblemQuery : IQuery<OneOf<string, SharedProblemDetails>>
{
  public sealed class Handler : IRequestHandler<T511ProblemQuery, OneOf<string, SharedProblemDetails>>
  {
    public ValueTask<OneOf<string, SharedProblemDetails>> Handle(T511ProblemQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      OneOf<string, SharedProblemDetails> problem = new SharedProblemDetails
      {
        Type = "https://example.test/t511",
        Title = "Bad input",
        Status = 17,
        Detail = "too small"
      };
      return ValueTask.FromResult(problem);
    }
  }
}

[Operation("t511badstatus")]
public sealed class T511BadStatusQuery : IQuery<OneOf<string, SharedProblemDetails>>
{
  public sealed class Handler : IRequestHandler<T511BadStatusQuery, OneOf<string, SharedProblemDetails>>
  {
    public ValueTask<OneOf<string, SharedProblemDetails>> Handle(T511BadStatusQuery query, CancellationToken cancellationToken)
    {
      _ = query;
      _ = cancellationToken;
      OneOf<string, SharedProblemDetails> problem = new SharedProblemDetails
      {
        Type = "https://example.test/t511",
        Title = "Too big",
        Status = 999
      };
      return ValueTask.FromResult(problem);
    }
  }
}

}
