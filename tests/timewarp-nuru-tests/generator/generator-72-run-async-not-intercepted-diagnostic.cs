#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 547: a RunAsync() call the generator does not intercept compiled cleanly and threw
// "RunAsync was not intercepted" at runtime. The generator now finds RunAsync() calls by method
// symbol (generator-71 runs each context), and NURU_I001 warns at compile time for any NuruApp.RunAsync()
// invocation that no app intercepts, such as a call on a NuruApp parameter.
#endregion

#region Design
// Roslyn-hosted like generator-69, so the CI multi-mode assembly excludes it (CS0433) and it runs
// standalone. Assertions read the generator diagnostics and the compile errors of the output.
// The analyzers assembly shares parsing types with timewarp-nuru (CS0433); a real app loads it as an analyzer, not as a reference.
// target?.RunAsync(...) must be reported when it is neither intercepted nor otherwise handled.
// Each call binds to the app the local holds at that point; binding through the final value puts the first app's calls on the second and two interceptors for one call site fail to compile.
// A lambda or local function declared between two assignments runs after the second, so source order would bind it to the first app; a captured local assigned two apps is not traced.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen72RunAsyncNotIntercepted
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class RunAsyncNotInterceptedTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RunAsyncNotInterceptedTests>();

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

    public static async Task Should_warn_only_for_discarded_top_level_exit_codes()
    {
      const string Source = """
        using TimeWarp.Nuru;
        NuruApp app = NuruApp.CreateBuilder()
          .Map("work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        await app.RunAsync(args);
        await app.RunAsync(args).ConfigureAwait(false);
        _ = await app.RunAsync(args);
        int code = await app.RunAsync(args);
        async System.Threading.Tasks.Task Local() { await app.RunAsync(args); }
        return await app.RunAsync(args);
        """;

      GeneratorRun generatorRun = Run(Source);
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] warnings = [.. generatorRun.GeneratorDiagnostics.Where(diagnostic => diagnostic.Id == "NURU_I002")];
      warnings.Length.ShouldBe(3, Describe(generatorRun.GeneratorDiagnostics));
      for (int i = 0; i < warnings.Length; i++)
      {
        warnings[i].Severity.ShouldBe(DiagnosticSeverity.Warning);
        warnings[i].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(4 + i);
      }

      await Task.CompletedTask;
    }

    public static async Task Should_warn_only_for_untraced_repl_calls()
    {
      const string Source = """
        using TimeWarp.Nuru;
        NuruApp app = NuruApp.CreateBuilder()
          .AddRepl()
          .Map("work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        await app.RunReplAsync();
        return await app.RunAsync(args);

        static System.Threading.Tasks.Task<int>? Run(NuruApp? target) => target?.RunReplAsync();
        """;

      GeneratorRun generatorRun = Run(Source);
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] warnings = I001(generatorRun);
      warnings.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      warnings[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("RunReplAsync()");
      warnings[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(8);
      generatorRun.GeneratorDiagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "NURU_I002");

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_run_async_on_a_parameter()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        return await Runner.Run(app);

        static class Runner
        {
          public static Task<int> Run(NuruApp target) => target.RunAsync(["gen72-work"]);
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].Severity.ShouldBe(DiagnosticSeverity.Warning);
      i001[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'target'");
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(10);

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_run_async_on_a_method_result()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        return await Create().RunAsync(["gen72-work"]);

        static NuruApp Create() => NuruApp.CreateBuilder()
          .Map("gen72-work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'Create()'");

      await Task.CompletedTask;
    }

    public static async Task Should_not_warn_when_every_context_is_intercepted()
    {
      const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-work").WithHandler(() => "work").AsCommand().Done()
          .Build();

        List<int> codes = [];
        codes.Add((await app.RunAsync(["gen72-work"])));
        codes.Add(await app.RunAsync(["gen72-work"]).ConfigureAwait(false));
        int either = codes.Count > 0 ? await app.RunAsync(["gen72-work"]) : await app.RunAsync([]);
        Func<Task<int>> later = () => app!.RunAsync(["gen72-work"]);
        codes.Add(either + await later());
        codes.Add(await (app?.RunAsync(["gen72-work"]) ?? Task.FromResult(1)));
        return await Program2.Run();

        static class Program2
        {
          public static Task<int> Run() => NuruApp.CreateBuilder()
            .Map("gen72-other").WithHandler(() => "other").AsCommand().Done()
            .Build()
            .RunAsync(["gen72-other"]);
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_conditional_access_on_a_parameter()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-work").WithHandler(() => "work").AsCommand().Done()
          .Build();
        return await Runner.Run(app);

        static class Runner
        {
          public static Task<int> Run(NuruApp? target) => target?.RunAsync(["gen72-work"]) ?? Task.FromResult(1);
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'target'");
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(10);

      await Task.CompletedTask;
    }

    public static async Task Should_bind_a_reassigned_local_in_source_order()
    {
      const string Source = """
        using System.Collections.Generic;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        List<int> codes = [];
        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-first").WithHandler(() => "first").AsCommand().Done()
          .Build();
        await app.RunAsync(["gen72-first"]);
        codes.Add(await app.RunAsync(["gen72-first"]));

        app = NuruApp.CreateBuilder()
          .Map("gen72-second").WithHandler(() => "second").AsCommand().Done()
          .Build();
        await app.RunAsync(["gen72-second"]);
        codes.Add(await app.RunAsync(["gen72-second"]));
        return (await app.RunAsync(["gen72-second"])) + codes.Count;
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      I001(generatorRun).ShouldBeEmpty(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_a_lambda_that_captures_a_reassigned_local()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-first").WithHandler(() => "first").AsCommand().Done()
          .Build();
        Func<Task<int>> run = () => app.RunAsync(["gen72-second"]);
        app = NuruApp.CreateBuilder()
          .Map("gen72-second").WithHandler(() => "second").AsCommand().Done()
          .Build();
        return await run();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("'app'");
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(7);

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_a_local_function_that_captures_a_reassigned_local()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen72-first").WithHandler(() => "first").AsCommand().Done()
          .Build();
        Task<int> Run() => app.RunAsync(["gen72-second"]);
        app = NuruApp.CreateBuilder()
          .Map("gen72-second").WithHandler(() => "second").AsCommand().Done()
          .Build();
        return await Run();
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] i001 = I001(generatorRun);
      i001.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      i001[0].Location.GetLineSpan().StartLinePosition.Line.ShouldBe(6);

      await Task.CompletedTask;
    }
  }
}
