#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Checks pattern rules for fluent and attribute routes, including NURU_S011 for a raw catch-all that is not alone, and that a valid raw route
// is emitted with {**args} and the unstripped argv (__rawRouteArgs).
#endregion

#region Design
// Roslyn-hosted like generator-80, so the CI multi-mode assembly excludes it (CS0433) and it runs
// standalone. Each test compiles the generated source and reads its text.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen81RawCatchAllDiagnostic
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using System.Globalization;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class RawCatchAllDiagnosticTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RawCatchAllDiagnosticTests>();

    public static async Task Should_diagnose_fluent_raw_catchall_with_an_option_and_not_emit_it()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("tail {**args} --verbose").WithHandler((string[] args, bool verbose) => args.Length).AsCommand().Done()
          .Map("greet {name}").WithHandler((string name) => name).AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      Diagnostic? diagnostic = DiagnosticWithId(generatorDriverRunResult, "NURU_S011");
      diagnostic.ShouldNotBeNull();
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.Descriptor.Category.ShouldBe("RoutePattern.Semantic");
      diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("args");

      string generated = Generated(generatorDriverRunResult);
      generated.ShouldContain("// Route: greet {name}");
      generated.ShouldNotContain("// Route: tail {**args} --verbose");

      await Task.CompletedTask;
    }

    public static async Task Should_emit_raw_route_args_for_a_fluent_raw_catchall()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("tail {**args}").WithHandler((string[] args) => args.Length).AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      string generated = Generated(Run(Source));
      generated.ShouldContain("// Route: tail {**args}");
      generated.ShouldContain("routeArgs = __rawRouteArgs;");
      generated.ShouldContain("{**args}");

      await Task.CompletedTask;
    }

    public static async Task Should_emit_raw_route_args_for_an_endpoint()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("raw-tail")]
        public sealed class RawTailCommand : ICommand<Unit>
        {
          [Parameter(IsCatchAll = true, IsRaw = true)]
          public string[] Args { get; set; } = [];

          public sealed class Handler : IRequestHandler<RawTailCommand, Unit>
          {
            public ValueTask<Unit> Handle(RawTailCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      string generated = Generated(generatorDriverRunResult);
      generated.ShouldContain("// Route: raw-tail");
      generated.ShouldContain("routeArgs = __rawRouteArgs;");
      generated.ShouldContain("{**args}");
      DiagnosticWithId(generatorDriverRunResult, "NURU_S011").ShouldBeNull();

      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_endpoint_raw_catchall_with_another_parameter()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("raw-tail")]
        public sealed class RawTailCommand : ICommand<Unit>
        {
          [Parameter(Order = 0)]
          public string File { get; set; } = "";

          [Parameter(Order = 1, IsCatchAll = true, IsRaw = true)]
          public string[] Args { get; set; } = [];

          public sealed class Handler : IRequestHandler<RawTailCommand, Unit>
          {
            public ValueTask<Unit> Handle(RawTailCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);
        """;

      Diagnostic? diagnostic = DiagnosticWithId(Run(Source), "NURU_S011");
      diagnostic.ShouldNotBeNull();
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.Descriptor.Category.ShouldBe("RoutePattern.Semantic");

      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_israw_without_iscatchall()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("raw-tail")]
        public sealed class RawTailCommand : ICommand<Unit>
        {
          [Parameter(IsRaw = true)]
          public string Args { get; set; } = "";

          public sealed class Handler : IRequestHandler<RawTailCommand, Unit>
          {
            public ValueTask<Unit> Handle(RawTailCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);
        """;

      DiagnosticWithId(Run(Source), "NURU_S011").ShouldNotBeNull();

      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_raw_catchall_that_inherits_a_group_option()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRouteGroup("tool")]
        public abstract class ToolGroup
        {
          [GroupOption("verbose", "v")]
          public bool Verbose { get; set; }
        }

        [NuruRoute("raw-tail")]
        public sealed class RawTailCommand : ToolGroup, ICommand<Unit>
        {
          [Parameter(IsCatchAll = true, IsRaw = true)]
          public string[] Args { get; set; } = [];

          public sealed class Handler : IRequestHandler<RawTailCommand, Unit>
          {
            public ValueTask<Unit> Handle(RawTailCommand command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);
        """;

      DiagnosticWithId(Run(Source), "NURU_S011").ShouldNotBeNull();

      await Task.CompletedTask;
    }

    public static async Task Should_keep_optional_state_across_options_and_literals()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("move {from?} now to here").WithHandler(() => 0).AsCommand().Done()
          .Map("copy {src?} --mode {mode} {dest}").WithHandler(() => 0).AsCommand().Done()
          .Map("show {first?} --mode {mode} {second?}").WithHandler(() => 0).AsCommand().Done()
          .Map("valid {src} --mode {mode} {dest?}").WithHandler(() => 0).AsCommand().Done()
          .Build();
        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "NURU_S006").ShouldBe(2);
      generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "NURU_S002").ShouldBe(1);
      string generated = Generated(generatorDriverRunResult);
      generated.ShouldContain("// Route: valid");
      generated.ShouldNotContain("// Route: move");
      generated.ShouldNotContain("// Route: copy");
      generated.ShouldNotContain("// Route: show");
      await Task.CompletedTask;
    }

    public static async Task Should_reject_colliding_command_members_including_flags()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("deploy {force} --force").WithHandler(() => 0).AsCommand().Done()
          .Map("go --dry-run --dryRun").WithHandler(() => 0).AsCommand().Done()
          .Map("ok").WithHandler(() => 0).AsCommand().Done()
          .Build();
        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "NURU_S001").ShouldBe(2);
      Generated(generatorDriverRunResult).ShouldNotContain("// Route: deploy");
      Generated(generatorDriverRunResult).ShouldNotContain("// Route: go");
      await Task.CompletedTask;
    }

    public static async Task Should_check_endpoint_locals_without_synthesizing_command_properties()
    {
      const string Source = """
        #nullable enable
        using TimeWarp.Nuru;
        using TimeWarp.Mediator;

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);

        [NuruRoute("conflict")]
        public sealed class Conflict : ICommand<Unit>
        {
          [Option("force")] public bool Enabled { get; set; }
          [Option("level")] public string? Force { get; set; }

          public sealed class Handler : IRequestHandler<Conflict, Unit>
          {
            public ValueTask<Unit> Handle(Conflict command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }

        [NuruRoute("export")]
        public sealed class Export : ICommand<Unit>
        {
          [Parameter] public string Output { get; set; } = "";
          [Option("output")] public string? OutputPath { get; set; }

          public sealed class Handler : IRequestHandler<Export, Unit>
          {
            public ValueTask<Unit> Handle(Export command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "NURU_S001").ShouldBe(1);
      string generated = Generated(generatorDriverRunResult);
      generated.ShouldNotContain("// Route: conflict");
      generated.ShouldContain("// Route: export");
      await Task.CompletedTask;
    }

    public static async Task Should_validate_ordered_endpoint_parameters_and_inherited_aliases()
    {
      const string Source = """
        #nullable enable
        using TimeWarp.Nuru;
        using TimeWarp.Mediator;

        NuruApp app = NuruApp.CreateBuilder().DiscoverEndpoints().Build();
        app.RunAsync([]);

        [NuruRouteGroup("tool")]
        public abstract class ToolGroup
        {
          [GroupOption("verbose", "v")] public bool Verbose { get; set; }
        }

        [NuruRoute("copy")]
        public sealed class Copy : ToolGroup, ICommand<Unit>
        {
          [Parameter(Order = 1)] public string Dest { get; set; } = "";
          [Option("version", "v")] public bool Version { get; set; }
          [Parameter(Order = 0, Name = "version")] public string? Source { get; set; }

          public sealed class Handler : IRequestHandler<Copy, Unit>
          {
            public ValueTask<Unit> Handle(Copy command, CancellationToken cancellationToken) => Unit.ValueTask;
          }
        }
        """;

      GeneratorDriverRunResult generatorDriverRunResult = Run(Source);
      DiagnosticWithId(generatorDriverRunResult, "NURU_S001").ShouldNotBeNull();
      DiagnosticWithId(generatorDriverRunResult, "NURU_S005").ShouldNotBeNull();
      DiagnosticWithId(generatorDriverRunResult, "NURU_S006").ShouldNotBeNull();
      Generated(generatorDriverRunResult).ShouldNotContain("// Route: tool copy");
      await Task.CompletedTask;
    }

    private static Diagnostic? DiagnosticWithId(GeneratorDriverRunResult generatorDriverRunResult, string id)
    {
      foreach (Diagnostic diagnostic in generatorDriverRunResult.Diagnostics)
      {
        if (diagnostic.Id == id)
          return diagnostic;
      }

      return null;
    }

    private static string Generated(GeneratorDriverRunResult generatorDriverRunResult) =>
      string.Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    private static GeneratorDriverRunResult Run(string source)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);
      string trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in trusted.Split(Path.PathSeparator))
      {
        if (path.Length > 0)
          references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruRawCatchAll",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      return cSharpGeneratorDriver.RunGenerators(cSharpCompilation).GetRunResult();
    }
  }
}
