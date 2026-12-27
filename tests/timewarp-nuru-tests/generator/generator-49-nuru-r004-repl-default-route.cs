#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// NURU_R006 warns about spellings intercepted by REPL commands without preventing generation.
// NURU_R004: REPL AutoStartWhenEmpty makes a top-level default route unreachable.
// The generated interceptor starts the REPL when routeArgs.Length == 0 before user
// routes are matched, so Map("") / [NuruRoute("")] at the top level can never run.
// A "" route inside a group does not conflict. AutoStartWhenEmpty false, and apps
// that never call AddRepl(), do not report NURU_R004. A [NuruRoute("")] with a
// required positional parameter does not match an empty argument list, so it does
// not conflict. An optional parameter still matches that empty list and does.
// An endpoint [NuruRoute("")] with an optional parameter keeps its own location when a
// fluent Map("") is registered in the same app. The attribute span and the Map literal
// are different keys.
//
// Hosts NuruGenerator in a CSharpGeneratorDriver over in-memory source and inspects
// GeneratorDriverRunResult for NURU_R004. RunAsync is required so AppExtractor builds
// an AppModel and validation runs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen49NuruR004ReplDefaultRoute
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using System.Globalization;
  using System.Linq;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class NuruR004ReplDefaultRouteTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NuruR004ReplDefaultRouteTests>();

    private static GeneratorDriverRunResult RunNuruGenerator(string source)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruR004ReplDefaultRouteRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    private static bool HasR004(GeneratorDriverRunResult generatorDriverRunResult) =>
      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_R004")
      || generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).Any(diagnostic => diagnostic.Id == "NURU_R004");

    private static Diagnostic R004(GeneratorDriverRunResult generatorDriverRunResult) =>
      generatorDriverRunResult.Diagnostics.FirstOrDefault(diagnostic => diagnostic.Id == "NURU_R004")
      ?? generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).First(diagnostic => diagnostic.Id == "NURU_R004");

    private static string GeneratedSource(GeneratorDriverRunResult generatorDriverRunResult) =>
      string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    public static async Task Should_emit_nuru_r004_for_fluent_default_route()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .AddRepl(options => options.AutoStartWhenEmpty = true)
          .Map("").WithHandler(() => "fluent-default").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      Diagnostic diagnostic = R004(generatorDriverRunResult);

      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("AutoStartWhenEmpty");
      diagnostic.Location.IsInSource.ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_emit_nuru_r004_for_attributed_default_route()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("", Description = "Say hello")]
        public sealed class R004AttributedDefault : IQuery<string>
        {
          public sealed class Handler : IRequestHandler<R004AttributedDefault, string>
          {
            public ValueTask<string> Handle(R004AttributedDefault query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult("attributed-default");
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .Map<R004AttributedDefault>()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeTrue();
      generatorDriverRunResult.GeneratedTrees.ShouldBeEmpty();

      await Task.CompletedTask;
    }

    public static async Task Should_emit_nuru_r004_for_discovered_default_route()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("")]
        public sealed class R004DiscoveredDefault : IQuery<string>
        {
          public sealed class Handler : IRequestHandler<R004DiscoveredDefault, string>
          {
            public ValueTask<string> Handle(R004DiscoveredDefault query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult("discovered-default");
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .DiscoverEndpoints()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeTrue();
      generatorDriverRunResult.GeneratedTrees.ShouldBeEmpty();

      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_r004_for_empty_route_inside_fluent_group()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .AddRepl(options => options.AutoStartWhenEmpty = true)
          .WithGroupPrefix("git")
            .Map("")
              .WithHandler(() => "grouped-fluent-default")
              .AsCommand()
              .Done()
            .Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeFalse();
      GeneratedSource(generatorDriverRunResult).ShouldContain("grouped-fluent-default");

      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_r004_for_empty_route_inside_attributed_group()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRouteGroup("git")]
        public class R004GitGroup { }

        [NuruRoute("")]
        public sealed class R004GroupedDefault : R004GitGroup, IQuery<string>
        {
          public sealed class Handler : IRequestHandler<R004GroupedDefault, string>
          {
            public ValueTask<string> Handle(R004GroupedDefault query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult("grouped-attributed-default");
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .DiscoverEndpoints()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeFalse();
      GeneratedSource(generatorDriverRunResult).ShouldContain("R004GroupedDefault");

      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_r004_when_autostart_is_false()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .AddRepl(options => options.AutoStartWhenEmpty = false)
          .Map("").WithHandler(() => "autostart-off-default").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeFalse();
      GeneratedSource(generatorDriverRunResult).ShouldContain("autostart-off-default");

      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_r004_when_repl_is_not_added()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("").WithHandler(() => "no-repl-default").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeFalse();
      GeneratedSource(generatorDriverRunResult).ShouldContain("no-repl-default");

      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_r004_for_required_parameter_on_empty_pattern()
    {
      const string Source = """
        #nullable enable
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("")]
        public sealed class R004RequiredParamDefault : IQuery<string>
        {
          [Parameter]
          public string Name { get; set; } = "";

          public sealed class Handler : IRequestHandler<R004RequiredParamDefault, string>
          {
            public ValueTask<string> Handle(R004RequiredParamDefault query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult(query.Name);
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .Map<R004RequiredParamDefault>()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeFalse();
      GeneratedSource(generatorDriverRunResult).ShouldContain("R004RequiredParamDefault");

      await Task.CompletedTask;
    }

    public static async Task Should_emit_nuru_r004_for_optional_parameter_on_empty_pattern()
    {
      const string Source = """
        #nullable enable
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("")]
        public sealed class R004OptionalParamDefault : IQuery<string>
        {
          [Parameter]
          public string? Name { get; set; }

          public sealed class Handler : IRequestHandler<R004OptionalParamDefault, string>
          {
            public ValueTask<string> Handle(R004OptionalParamDefault query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult(query.Name ?? "");
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .Map<R004OptionalParamDefault>()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasR004(generatorDriverRunResult).ShouldBeTrue();
      generatorDriverRunResult.GeneratedTrees.ShouldBeEmpty();

      await Task.CompletedTask;
    }

    public static async Task Should_anchor_endpoint_nuru_r004_beside_fluent_empty_route()
    {
      const string Source = """
        #nullable enable
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("")]
        public sealed class R004EndpointBesideFluentEmpty : IQuery<string>
        {
          [Parameter]
          public string? Name { get; set; }

          public sealed class Handler : IRequestHandler<R004EndpointBesideFluentEmpty, string>
          {
            public ValueTask<string> Handle(R004EndpointBesideFluentEmpty query, CancellationToken cancellationToken)
            {
              return ValueTask.FromResult(query.Name ?? "");
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("").WithHandler(() => "fluent-default").AsCommand().Done()
          .Map<R004EndpointBesideFluentEmpty>()
          .AddRepl(options => { options.AutoStartWhenEmpty = true; })
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      List<Diagnostic> r004 = DiagnosticsWithId(generatorDriverRunResult, "NURU_R004");

      List<string> spans = [];
      foreach (Diagnostic diagnostic in r004)
      {
        diagnostic.Location.IsInSource.ShouldBeTrue();
        spans.Add((await diagnostic.Location.SourceTree!.GetTextAsync()).ToString(diagnostic.Location.SourceSpan));
      }

      r004.Count.ShouldBeGreaterThan(1);
      spans.ShouldContain("\"\"");
      spans.Any(span => span.Contains("NuruRoute", StringComparison.Ordinal)).ShouldBeTrue();

      await Task.CompletedTask;
    }

    public static async Task Should_warn_only_for_spellings_intercepted_by_the_repl()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .AddRepl(options => options.AutoStartWhenEmpty = false)
          .ConfigureHelp(options => options.ShowReplCommandsInCli = true)
          .Map("history {count:int?}").WithHandler((int? count) => "recent").AsQuery().Done()
          .Map("leave").WithAlias("q").WithHandler(() => "leave").AsCommand().Done()
          .Map("key-bindings show").WithHandler(() => "keys").AsQuery().Done()
          .Map("exit {code:int}").WithHandler((int code) => "code").AsCommand().Done()
          .Map("clear --force").WithHandler((bool force) => "clear").AsCommand().Done()
          .Map("cls --all").WithHandler(() => "all").AsCommand().Done()
          .Map("clear cache").WithHandler(() => "cache").AsCommand().Done()
          .Map("help").WithHandler(() => "custom-help").AsQuery().Done()
          .WithGroupPrefix("admin")
            .Map("cls").WithHandler(() => "grouped").AsCommand().Done()
          .Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      List<Diagnostic> diagnostics = DiagnosticsWithId(generatorDriverRunResult, "NURU_R006");
      diagnostics.Count.ShouldBe(4);
      foreach (string command in new[] { "history", "q", "key-bindings", "clear" })
      {
        Diagnostic diagnostic = diagnostics.Single(candidateDiagnostic => candidateDiagnostic.GetMessage(CultureInfo.InvariantCulture).Contains($"'{command}'", StringComparison.Ordinal));
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
        diagnostic.Location.IsInSource.ShouldBeTrue();
      }

      string generated = GeneratedSource(generatorDriverRunResult);
      generated.ShouldContain("custom-help");
      generated.ShouldContain("Show REPL key bindings");
      generated.ShouldNotContain("Show REPL help");
      await Task.CompletedTask;
    }

    public static async Task Should_allow_builtin_names_without_repl()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("history").WithHandler(() => "recent").AsQuery().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R006").ShouldBeEmpty();
      GeneratedSource(generatorDriverRunResult).ShouldContain("recent");
      await Task.CompletedTask;
    }

    private static List<Diagnostic> DiagnosticsWithId(GeneratorDriverRunResult generatorDriverRunResult, string id) =>
      [.. generatorDriverRunResult.Diagnostics.Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics)).Where(diagnostic => diagnostic.Id == id).Distinct()];
  }
}
