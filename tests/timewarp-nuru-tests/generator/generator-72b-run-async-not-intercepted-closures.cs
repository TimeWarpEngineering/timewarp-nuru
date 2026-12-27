#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 547: NURU_I001 for RunAsync() calls inside closures and local functions: reassigned locals, nested lambdas,
// null-initialized locals, method groups, and extraction errors elsewhere in the compilation.
#endregion

#region Design
// Roslyn-hosted like generator-69, so the CI multi-mode assembly excludes it (CS0433) and it runs
// standalone. Assertions read the generator diagnostics and the compile errors of the output.
// The analyzers assembly shares parsing types with timewarp-nuru (CS0433); a real app loads it as an analyzer, not as a reference.
// When a lambda assigns a captured local and then runs it, its own interpretation binds that call; the outer walk must not bind it too (CS9153).
// An inner lambda runs after the outer method assigns a later app, so binding it to the earlier one runs the wrong app; likewise an argument runs while app is still the earlier one.
// A null initializer, null!, (null), default!, a cast of null and a later app = null! hold no app, so the one Build() assignment still traces the closure call.
// A method group conversion is not an invocation, so there is no call site to report.
// An extraction error must not suppress every NURU_I001 in the compilation; only calls in the failed app's scope are quiet, and a parameter call elsewhere still warns.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen72RunAsyncNotInterceptedClosures
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class RunAsyncNotInterceptedClosureTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RunAsyncNotInterceptedClosureTests>();

    private sealed record GeneratorRun(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileErrors);

    private static GeneratorRun Run(string source)
    {
      CSharpParseOptions cSharpParseOptions = CSharpParseOptions.Default
        .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "TimeWarp.Nuru.Generated")]);
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, cSharpParseOptions, path: "app.cs");

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        if (Path.GetFileNameWithoutExtension(path) == "TimeWarp.Nuru.Analyzers")
          continue;
        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen72App",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      ImmutableArray<Diagnostic> errors = [.. outputCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      return new GeneratorRun(generatorDiagnostics, errors);
    }

    private static Diagnostic[] I001(GeneratorRun generatorRun) =>
      [.. generatorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "NURU_I001")];

    private static string Describe(IEnumerable<Diagnostic> diagnostics) =>
      string.Join("\n", diagnostics.Select(static diagnostic => diagnostic.ToString()));

    public static async Task Should_bind_a_closure_call_to_the_app_the_closure_assigns()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-first").WithHandler(() => "first").AsCommand().Done()
          .Build();
        Func<Task<int>> rebuild = async () =>
        {
          app = NuruApp.CreateBuilder()
            .Map("gen72-second").WithHandler(() => "second").AsCommand().Done()
            .Build();
          return await app.RunAsync(["gen72-second"]);
        };
        await app.RunAsync(["gen72-first"]);
        return await rebuild();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_a_nested_lambda_that_captures_a_reassigned_local()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder().Map("gen72-a").WithHandler(() => "a").AsCommand().Done().Build();
        Func<Func<Task<int>>> make = () =>
        {
          app = NuruApp.CreateBuilder().Map("gen72-b").WithHandler(() => "b").AsCommand().Done().Build();
          return () => app.RunAsync(["gen72-c"]);
        };
        Func<Task<int>> run = make();
        app = NuruApp.CreateBuilder().Map("gen72-c").WithHandler(() => "c").AsCommand().Done().Build();
        return await run();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(8);

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_a_closure_call_before_the_closure_assigns_the_local()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder().Map("gen72-a").WithHandler(() => "a").AsCommand().Done().Build();
        Func<int> run = () =>
        {
          int code = Check(app.RunAsync(["gen72-a"]));
          app = NuruApp.CreateBuilder().Map("gen72-b").WithHandler(() => "b").AsCommand().Done().Build();
          return code;
        };
        return run();

        static int Check(Task<int> task) => task.GetAwaiter().GetResult();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(7);

      await Task.CompletedTask;
    }

    public static async Task Should_bind_a_closure_call_when_the_local_starts_null()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp? app = null;
        app = NuruApp.CreateBuilder().Map("gen72-work").WithHandler(() => "work").AsCommand().Done().Build();
        Func<Task<int>> run = () => app!.RunAsync(["gen72-work"]);
        return await run();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_bind_a_closure_call_when_the_local_starts_null_wrapped()
    {
      string[] nullWrites =
      [
        "NuruApp app = null!;",
        "NuruApp? app = (null);",
        "NuruApp app = default!;",
        "NuruApp? app = (NuruApp?)null;",
        "NuruApp? app = (NuruApp?)(default);",
        "NuruApp app = null!; app = (null)!;",
      ];

      foreach (string nullWrite in nullWrites)
      {
        string source = $$"""
          using System;
          using System.Threading.Tasks;
          using TimeWarp.Nuru;

          {{nullWrite}}
          app = NuruApp.CreateBuilder().Map("gen72-work").WithHandler(() => "work").AsCommand().Done().Build();
          Func<Task<int>> run = () => app!.RunAsync(["gen72-work"]);
          return await run();
          """;

        GeneratorRun generatorRun = Run(source);

        generatorRun.CompileErrors.ShouldBeEmpty($"{nullWrite}\n{Describe(generatorRun.CompileErrors)}");
        I001(generatorRun).ShouldBeEmpty($"{nullWrite}\n{Describe(generatorRun.GeneratorDiagnostics)}");
      }

      await Task.CompletedTask;
    }

    public static async Task Should_not_warn_for_a_method_group()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        Func<string[], Task<int>> run = app.RunAsync;
        return await run(["gen72-work"]);
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_not_add_a_warning_to_an_extraction_error()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-work {").WithHandler(() => "work").AsCommand().Done()
          .Build();
        return await app.RunAsync(["gen72-work"]);
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error, Describe(generatorRun.GeneratorDiagnostics));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_not_add_a_warning_to_an_endpoint_error()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        return await app.RunAsync(["gen72-work"]);

        public interface IMissingService { }

        [NuruRoute("gen72-work")]
        public sealed class Work : IQuery<string>
        {
          public sealed class Handler(IMissingService service) : IRequestHandler<Work, string>
          {
            public ValueTask<string> Handle(Work query, CancellationToken cancellationToken)
              => ValueTask.FromResult(service.ToString()!);
          }
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.ShouldContain(static diagnostic => diagnostic.Id == "NURU050", Describe(generatorRun.GeneratorDiagnostics));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_count_logging_from_an_excluded_app()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp broken = NuruApp.CreateBuilder()
          .ConfigureServices(s => s.AddLogging())
          .Map("gen72-work {").WithHandler(() => "work").AsCommand().Done()
          .Build();
        await broken.RunAsync(args);
        NuruApp valid = NuruApp.CreateBuilder()
          .Map("gen72-log").WithHandler((ILogger<Category> logger) => "ok").AsCommand().Done()
          .Build();
        return await valid.RunAsync(args);

        public sealed class Category { }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error, Describe(generatorRun.GeneratorDiagnostics));
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_still_warn_elsewhere_when_another_app_has_an_extraction_error()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp broken = NuruApp.CreateBuilder()
          .Map("gen72-work {").WithHandler(() => "work").AsCommand().Done()
          .Build();
        await broken.RunAsync(["gen72-work"]);
        return await Runner.Run();

        static class Runner
        {
          public static async Task<int> Run()
          {
            NuruApp valid = NuruApp.CreateBuilder()
              .Map("gen72-valid").WithHandler(() => "valid").AsCommand().Done()
              .Build();
            await valid.RunAsync(["gen72-valid"]);
            return await RunTarget(valid);
          }

          static Task<int> RunTarget(NuruApp target) => target.RunAsync(["gen72-valid"]);
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.ShouldContain(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error, Describe(generatorRun.GeneratorDiagnostics));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'target'");

      await Task.CompletedTask;
    }
  }
}
