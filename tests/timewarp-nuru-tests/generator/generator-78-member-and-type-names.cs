#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp
#:package Microsoft.Extensions.Http

#region Purpose
// Task 591-006: an endpoint property named Type must not splice @ into a longer local,
// and a handler that returns an enum must emit the global:: name so two same-named enums compile.
#endregion

#region Design
// Each case compiles an app in memory and runs the Nuru generator. The analyzers assembly is left
// out of the references (CS0433). The keyword case requires the generated source to keep __bound_type as
// its own identifier and to compile. The collision case imports both namespaces and requires the
// handler signature, the result local, and the render cast to use global:: names.
// Roslyn-hosted, so the CI multi-mode assembly excludes it. Standalone runs it.
// A short Mode used as a type is not preceded by . or :, whereas global::Ns1.Mode is; a property named Mode (the route parameter) is followed by { so it is not a type use.
// A real app loads the analyzers assembly as an analyzer, not as a reference (CS0433).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen78MemberAndTypeNames
{
  using System.Collections.Immutable;
  using System.Text.RegularExpressions;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class MemberAndTypeNameTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MemberAndTypeNameTests>();

    private static readonly Regex ShortModeRegex = new(
      @"(?<![:.\w])Mode(?=\s+(?!{)|\)|>|,)",
      RegexOptions.CultureInvariant);

    private sealed record CompileResult(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileDiagnostics,
      string Generated);

    private static CompileResult Compile(string source)
    {
      CSharpParseOptions cSharpParseOptions = CSharpParseOptions.Default
        .WithLanguageVersion(LanguageVersion.Preview)
        .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "TimeWarp.Nuru.Generated")]);
      SyntaxTree treeSyntaxTree = CSharpSyntaxTree.ParseText(source, cSharpParseOptions, path: "app.cs");

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        if (Path.GetFileNameWithoutExtension(path) == "TimeWarp.Nuru.Analyzers")
          continue;

        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen78MemberAndTypeNames",
        syntaxTrees: [treeSyntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      string generated = string.Join(
        "\n",
        outputCompilation.SyntaxTrees
          .Where(static syntaxTree => syntaxTree.FilePath.Contains("NuruGenerator", StringComparison.Ordinal))
          .Select(static syntaxTree => syntaxTree.GetText().ToString()));
      return new CompileResult(generatorDiagnostics, outputCompilation.GetDiagnostics(), generated);
    }

    private static string Describe(IEnumerable<Diagnostic> diagnostics) =>
      string.Join("\n", diagnostics.Select(static diagnostic =>
      {
        SyntaxTree? syntaxTree = diagnostic.Location.SourceTree;
        if (syntaxTree is null || !diagnostic.Location.IsInSource)
          return diagnostic.ToString();

        int line = diagnostic.Location.GetLineSpan().StartLinePosition.Line;
        return diagnostic + "\n    > " + syntaxTree.GetText().Lines[line].ToString().Trim();
      }));

    private static void ShouldCompile(CompileResult compileResult)
    {
      Diagnostic[] generatorErrors = [.. compileResult.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      generatorErrors.ShouldBeEmpty(Describe(generatorErrors));

      Diagnostic[] compileErrors = [.. compileResult.CompileDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      compileErrors.ShouldBeEmpty(Describe(compileErrors));
    }

    private const string ConsumerUsings = """
      using System;
      using System.Net.Http;
      using System.Threading;
      using System.Threading.Tasks;
      using Microsoft.Extensions.DependencyInjection;
      using Microsoft.Extensions.Logging;
      using Microsoft.Extensions.Options;
      using TimeWarp.Mediator;
      using TimeWarp.Nuru;

      """;

    public static async Task Should_compile_deterministic_bindings_and_moved_source()
    {
      (string Source, string[] Markers)[] cases =
      [
        ("""
          NuruApp app = NuruApp.CreateBuilder()
            .Map("go {app} {result} {configuration} {routeArgs} {fromRepl} {cancellationToken}")
            .WithAlias("run").WithAlias("start")
            .WithHandler((string app, string result, string configuration, string routeArgs, string fromRepl, string cancellationToken) => result)
            .AsQuery().Done().Build();
          return await app.RunAsync(args);
          """, ["alias_skip_0_0:;", "alias_skip_0_1:;", "__bound_result"]),
        ("""
          using Microsoft.Extensions.Configuration;
          NuruApp app = NuruApp.CreateBuilder().AddConfiguration()
            .ConfigureServices(s => s.AddSingleton<IBox, Box>())
            .Map("read").WithHandler((IBox result, IBox app, IConfiguration configuration,
              IOptions<Settings> options, IBox optionsValue) => "ok").AsQuery().Done().Build();
          return await app.RunAsync(args);
          public interface IBox { }
          public sealed class Box(ILogger<A.Item> first, ILogger<A_Item> second) : IBox;
          namespace A { public sealed class Item; }
          public sealed class A_Item;
          public sealed class Settings { }
          """, ["__bound_result", "__bound_app", "__bound_configuration = configuration", "__bound_optionsValue", "__result =",
            "__fw_ILogger_A_002EItem", "__fw_ILogger_A_005FItem"]),
        ("""
          NuruApp app = NuruApp.CreateBuilder().AddBehavior(typeof(B<int>))
            .Map("run").WithHandler(() => "ok").AsQuery().Done().Build();
          return await app.RunAsync(args);
          public sealed class B<T> : INuruBehavior
          {
            public ValueTask HandleAsync(BehaviorContext context, Func<ValueTask> proceed) => proceed();
          }
          """, ["__behavior_B_003C"]),
        ("""
          using Defaults = Domain.Values;
          NuruApp app = NuruApp.CreateBuilder().Map<Pick>().Build();
          return await app.RunAsync(args);
          namespace Domain { public static class Values { public static string First => "a"; } }
          [NuruRoute("pick")]
          public sealed class Pick : ICommand<int>
          {
            [Option("letter")] public char? Letter { get; set; }
            [Option("name")] public string Name { get; set; } = Defaults.First ?? "!";
            public sealed class Handler(ILogger<Pick> result) : IRequestHandler<Pick, int>
            {
              public ValueTask<int> Handle(Pick command, CancellationToken token) => ValueTask.FromResult(0);
            }
          }
          """, ["char? __bound_letter", "global::Domain.Values.First"]),
        ("""
          using Setup = Domain.Settings;
          NuruApp app = NuruApp.CreateBuilder()
            .ConfigureServices(s =>
            {
              s.AddSingleton<IBox, Box<int>>();
              s.AddLogging(b => b.SetMinimumLevel(Setup.Level));
              s.AddHttpClient<Client>(c => { Setup.Apply(c); c.BaseAddress = new Uri("https://c.example/"); });
            })
            .Map("run").Implements<ITag>(t => t.Tag = Setup.Tag)
            .WithHandler((IBox box) => "ok").AsQuery().Done().Build();
          NuruApp other = NuruApp.CreateBuilder()
            .ConfigureServices(s => s.AddHttpClient<Client>(c => Setup.Apply(c)))
            .Map("other").WithHandler(() => "ok").AsQuery().Done().Build();
          await app.RunAsync(args);
          return await other.RunAsync(args);
          public interface IBox { }
          public sealed class Box<T> : IBox;
          public sealed class Client(HttpClient client) { public HttpClient ClientValue => client; }
          public interface ITag { string Tag { get; set; } }
          namespace Domain
          {
            public static class Settings
            {
              public const string Tag = "example";
              public const LogLevel Level = LogLevel.Warning;
              public static void Apply(HttpClient c) { }
            }
          }
          """, ["__svc_Box", "global::Domain.Settings.Apply(c)", "https://c.example/", "global::Domain.Settings.Tag", "global::Domain.Settings.Level"]),
        ("""
          using Item = Domain.Service;
          NuruApp app = NuruApp.CreateBuilder().UseMicrosoftDependencyInjection()
            .ConfigureServices(s => s.AddSingleton<Domain.IService, Item>())
            .Map("run").WithHandler((Domain.IService item) => "ok").AsQuery().Done().Build();
          return await app.RunAsync(args);
          namespace Domain { public interface IService { } public sealed class Service : IService; }
          """, ["AddSingleton<global::Domain.IService, global::Domain.Service>"])
      ];

      foreach ((string source, string[] markers) in cases)
      {
        CompileResult compileResult = Compile(ConsumerUsings + source);
        ShouldCompile(compileResult);
        foreach (string marker in markers)
          compileResult.Generated.ShouldContain(marker, Case.Sensitive, $"generated code lacks {marker}");
      }

      await Task.CompletedTask;
    }

    public static async Task Should_construct_only_accessible_parameterless_validators()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder().AddConfiguration()
          .Map("read").WithHandler((IOptions<Settings> options) => options.Value.Name).AsQuery().Done().Build();
        return await app.RunAsync(args);
        public sealed class Settings { public string Name { get; set; } = ""; }
        public static class Container
        {
          private sealed class Hidden : ValidatorBase;
        }
        public sealed class NeedsArgument(string name) : ValidatorBase;
        public sealed class HiddenConstructor : ValidatorBase { private HiddenConstructor() { } }
        public abstract class ValidatorBase : IValidateOptions<Settings>
        {
          public ValidateOptionsResult Validate(string? name, Settings options) => ValidateOptionsResult.Success;
        }
        """;

      foreach (bool includeValid in new[] { false, true })
      {
        string source = includeValid ? Source + "\ninternal sealed class Valid : ValidatorBase { internal Valid() { } }" : Source;
        CompileResult compileResult = Compile(ConsumerUsings + source);
        ShouldCompile(compileResult);
        string generated = compileResult.Generated;
        generated.ShouldContain("global::Settings");
        generated.Contains("new global::Valid()", StringComparison.Ordinal).ShouldBe(includeValid);
      }

      await Task.CompletedTask;
    }

    public static async Task Should_compile_endpoint_property_named_type()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<Gen78KindCommand>()
          .Map<Gen78CountCommand>()
          .Map<Gen78ManyCommand>()
          .Build();

        return await app.RunAsync(args);

        public enum Gen78Kind { One, Two }

        [NuruRoute("kind")]
        public sealed class Gen78KindCommand : ICommand<int>
        {
          [Option("type")]
          public Gen78Kind Type { get; set; }

          public sealed class Handler : IRequestHandler<Gen78KindCommand, int>
          {
            public ValueTask<int> Handle(Gen78KindCommand command, CancellationToken cancellationToken)
              => ValueTask.FromResult((int)command.Type);
          }
        }

        [NuruRoute("count")]
        public sealed class Gen78CountCommand : ICommand<int>
        {
          [Option("type")]
          public int? Type { get; set; }

          public sealed class Handler : IRequestHandler<Gen78CountCommand, int>
          {
            public ValueTask<int> Handle(Gen78CountCommand command, CancellationToken cancellationToken)
              => ValueTask.FromResult(command.Type ?? 0);
          }
        }

        [NuruRoute("many")]
        public sealed class Gen78ManyCommand : ICommand<int>
        {
          [Option("type")]
          public Gen78Kind[] Type { get; set; } = [];

          public sealed class Handler : IRequestHandler<Gen78ManyCommand, int>
          {
            public ValueTask<int> Handle(Gen78ManyCommand command, CancellationToken cancellationToken)
              => ValueTask.FromResult(command.Type.Length);
          }
        }
        """;

      CompileResult compileResult = Compile(Source);
      ShouldCompile(compileResult);

      compileResult.Generated.ShouldContain("__bound_type");
      compileResult.Generated.ShouldContain("__enumConverter___bound_type_");
      compileResult.Generated.ShouldContain("____bound_type_parsed_");
      compileResult.Generated.ShouldContain("__i___bound_type_");
      compileResult.Generated.ShouldNotContain("_@");
      compileResult.Generated.ShouldNotContain("@type_");

      await Task.CompletedTask;
    }

    public static async Task Should_qualify_handler_return_types_when_enum_names_collide()
    {
      const string Source = """
        global using Ns1;
        global using Ns2;
        using System.Threading.Tasks;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("one --mode {mode}").WithHandler((global::Ns1.Mode mode) => mode).AsQuery().Done()
          .Map("two --kind {kind}").WithHandler((global::Ns2.Mode kind) => kind).AsQuery().Done()
          .Map("three --mode {mode}").WithHandler(Gen78Handlers.ReturnMode).AsQuery().Done()
          .Map("four --mode {mode}").WithHandler(async (global::Ns1.Mode mode) => mode).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        namespace Ns1 { public enum Mode { Fast, Slow } }
        namespace Ns2 { public enum Mode { Red, Blue } }

        public static class Gen78Handlers
        {
          public static global::Ns1.Mode ReturnMode(global::Ns1.Mode mode) => mode;
        }
        """;

      CompileResult compileResult = Compile(Source);
      ShouldCompile(compileResult);

      compileResult.Generated.ShouldContain("global::Ns1.Mode __result");
      compileResult.Generated.ShouldContain("global::Ns2.Mode __result");
      compileResult.Generated.ShouldContain("global::System.Threading.Tasks.Task<global::Ns1.Mode>");
      List<string> shortNames = [];
      foreach (string line in compileResult.Generated.Split('\n'))
      {
        if (ShortModeRegex.IsMatch(line))
          shortNames.Add(line.Trim());
      }

      shortNames.ShouldBeEmpty(string.Join("\n", shortNames));

      await Task.CompletedTask;
    }

    public static async Task Should_qualify_unit_return_type()
    {
      const string Source = """
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("ping").WithHandler(async () => { await Task.Yield(); return Unit.Value; }).AsCommand().Done()
          .Build();

        return await app.RunAsync(args);
        """;

      CompileResult compileResult = Compile(Source);
      ShouldCompile(compileResult);
      compileResult.Generated.ShouldContain("global::TimeWarp.Mediator.Unit __result");
      compileResult.Generated.ShouldNotContain("\n    Unit __result");

      await Task.CompletedTask;
    }
  }
}
