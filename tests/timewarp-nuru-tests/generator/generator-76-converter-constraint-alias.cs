#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 584: IRouteTypeConverter.ConstraintAlias in a route pattern ({at:point}) and an unknown
// type constraint. The generator used to ignore ConstraintAlias, so {at:point} fell through
// every emitter: the positional path left `at` undeclared (CS0103) and the option and --json-args
// paths assigned a string to the converter's target type (CS0029), with no Nuru diagnostic.
#endregion

#region Design
// Each case compiles an app in memory with Roslyn and runs the Nuru generator on it. The alias case
// requires zero errors from the generator and from the compile of its output. The unknown-constraint
// cases require NURU_S010, name the subject (parameter or option) it reports, and require the compile
// of the generated output to have no errors: NURU_S010 is the only error, never CS0103 / CS0029 in
// generated code (review M1). A converter whose ConstraintAlias is not a compile-time constant cannot be
// read, so its alias reports NURU_S010 too. A typed catch-all and a repeated option have no custom
// converter path, so a converter constraint there reports NURU_S010. Their built-in element types
// include Uri, FileInfo, and DirectoryInfo, which have no TryParse (review M2).
// Roslyn-hosted (the analyzers library collides with timewarp-nuru's parsing types, CS0433), so it
// runs in the standalone phase.
// A real app loads the analyzers assembly as an analyzer, not as a reference (CS0433).
// Errors carry the offending line so a failure names what the emitter wrote.
// The generated output must compile even when NURU_S010 reports a route.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen76ConverterConstraintAlias
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class ConverterConstraintAliasTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ConverterConstraintAliasTests>();

    private const string Usings = """
      using System;
      using System.Threading.Tasks;
      using TimeWarp.Nuru;

      """;

    private const string PointTypes = """
      public enum Gen76Shade { Light, Dark }

      public readonly record struct Gen76Point(int X, int Y);

      public sealed class Gen76PointConverter : IRouteTypeConverter
      {
        public Type TargetType => typeof(Gen76Point);
        public string? ConstraintAlias => "point";

        public bool TryConvert(string value, out object? result) =>
          (result = new Gen76Point(int.Parse(value.Split(',')[0]), int.Parse(value.Split(',')[1]))) is not null;
      }
      """;

    private sealed record CompileResult(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileDiagnostics,
      string Generated);

    private static CompileResult Compile(string source)
    {
      CSharpParseOptions cSharpParseOptions = CSharpParseOptions.Default
        .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "TimeWarp.Nuru.Generated")]);
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(Usings + source, cSharpParseOptions, path: "app.cs");

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        if (Path.GetFileNameWithoutExtension(path) == "TimeWarp.Nuru.Analyzers")
          continue;
        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen76ConverterAliasApp",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      string generated = string.Join(
        "\n",
        outputCompilation.SyntaxTrees
          .Where(static eachSyntaxTree => eachSyntaxTree.FilePath.Contains("NuruGenerator", StringComparison.Ordinal))
          .Select(static eachSyntaxTree => eachSyntaxTree.GetText().ToString()));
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

    private static Diagnostic[] S010(CompileResult compileResult) =>
      [.. compileResult.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "NURU_S010")];

    private static void ShouldCompileGeneratedCode(CompileResult compileResult)
    {
      Diagnostic[] compileErrors = [.. compileResult.CompileDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      compileErrors.ShouldBeEmpty(Describe(compileErrors));
    }

    public static async Task Should_compile_routes_that_name_a_converter_by_its_alias()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder()
          .AddTypeConverter(new Gen76PointConverter())
          .AddTypeConverter(new Gen76Geo.SpotParser())
          .Map("point {at:point}").WithHandler((Gen76Point at) => at.X).AsQuery().Done()
          .Map("point-maybe {at:point?}").WithHandler((Gen76Point? at) => at?.X ?? 0).AsQuery().Done()
          .Map("point-option --at {at:point}").WithHandler((Gen76Point at) => at.Y).AsQuery().Done()
          .Map("point-type {at:Gen76Point}").WithHandler((Gen76Point at) => at.X).AsQuery().Done()
          .Map("spot {where:spot}").WithHandler((Gen76Geo.Spot where) => where.Name).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        namespace Gen76Geo
        {
          public sealed record Spot(string Name);

          public sealed class SpotParser : IRouteTypeConverter
          {
            private const string Alias = "spot";

            public Type TargetType { get { return typeof(Spot); } }
            public string? ConstraintAlias { get { return Alias; } }

            public bool TryConvert(string value, out object? result)
            {
              result = new Spot(value);
              return true;
            }
          }
        }

        """ + PointTypes;

      CompileResult compileResult = Compile(Source);

      Diagnostic[] generatorErrors = [.. compileResult.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      generatorErrors.ShouldBeEmpty(Describe(generatorErrors));

      ShouldCompileGeneratedCode(compileResult);

      compileResult.Generated.ShouldContain("new global::Gen76PointConverter()");
      compileResult.Generated.ShouldContain("new global::Gen76Geo.SpotParser()");
      compileResult.Generated.ShouldContain("global::Gen76Geo.Spot");

      await Task.CompletedTask;
    }

    public static async Task Should_report_unknown_constraint_on_parameter_and_option()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder()
          .AddTypeConverter(new Gen76PointConverter())
          .Map("where {at:nowhere}").WithHandler((Gen76Point at) => at.X).AsQuery().Done()
          .Map("where-maybe {at:nowhere?}").WithHandler((Gen76Point? at) => at?.X ?? 0).AsQuery().Done()
          .Map("where-option --at {at:elsewhere}").WithHandler((Gen76Point at) => at.Y).AsQuery().Done()
          .Map("where-all {*points:point}").WithHandler((Gen76Point[] points) => points.Length).AsQuery().Done()
          .Map("where-many --to {to:point}*").WithHandler((Gen76Point[] to) => to.Length).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        """ + PointTypes;

      CompileResult compileResult = Compile(Source);
      Diagnostic[] s010 = S010(compileResult);

      s010.Length.ShouldBe(5, Describe(s010));
      s010.ShouldAllBe(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
      s010.Count(static diagnostic => diagnostic.GetMessage(null).Contains("Parameter 'at'", StringComparison.Ordinal)
        && diagnostic.GetMessage(null).Contains("'nowhere'", StringComparison.Ordinal)).ShouldBe(2, Describe(s010));
      s010.ShouldContain(static diagnostic => diagnostic.GetMessage(null).Contains("Option '--at'", StringComparison.Ordinal)
        && diagnostic.GetMessage(null).Contains("'elsewhere'", StringComparison.Ordinal));
      s010.ShouldContain(static diagnostic => diagnostic.GetMessage(null).Contains("Catch-all parameter 'points'", StringComparison.Ordinal)
        && diagnostic.GetMessage(null).Contains("'point'", StringComparison.Ordinal));
      s010.ShouldContain(static diagnostic => diagnostic.GetMessage(null).Contains("Option '--to'", StringComparison.Ordinal)
        && diagnostic.GetMessage(null).Contains("repeated option", StringComparison.Ordinal));
      s010.ShouldAllBe(static diagnostic => diagnostic.Location.IsInSource);

      ShouldCompileGeneratedCode(compileResult);

      await Task.CompletedTask;
    }

    public static async Task Should_not_report_known_constraints()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder()
          .AddTypeConverter(new Gen76PointConverter())
          .Map("known {count:int} {when:DateTime?}").WithHandler((int count, DateTime? when) => count).AsQuery().Done()
          .Map("shade {shade:Gen76Shade} --also {other:Gen76Shade?}")
            .WithHandler((Gen76Shade shade, Gen76Shade? other) => shade).AsQuery().Done()
          .Map("by-type {at:Gen76Point}").WithHandler((Gen76Point at) => at.X).AsQuery().Done()
          .Map("by-alias {at:point} --to {to:point?}").WithHandler((Gen76Point at, Gen76Point? to) => at.X).AsQuery().Done()
          .Map("sum {*values:int}").WithHandler((int[] values) => values.Length).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        """ + PointTypes;

      Diagnostic[] s010 = S010(Compile(Source));
      s010.ShouldBeEmpty(Describe(s010));

      await Task.CompletedTask;
    }

    public static async Task Should_convert_uri_fileinfo_and_directoryinfo_lists()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder()
          .Map("files {*files:FileInfo}").WithHandler((System.IO.FileInfo[] files) => files.Length).AsQuery().Done()
          .Map("urls {*urls:uri}").WithHandler((Uri[] urls) => urls.Length).AsQuery().Done()
          .Map("dirs --dir {dir:DirectoryInfo}*").WithHandler((System.IO.DirectoryInfo[] dir) => dir.Length).AsQuery().Done()
          .Map("links --link {link:Uri}*").WithHandler((Uri[] link) => link.Length).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        """;

      CompileResult compileResult = Compile(Source);
      Diagnostic[] s010 = S010(compileResult);
      s010.ShouldBeEmpty(Describe(s010));
      ShouldCompileGeneratedCode(compileResult);

      await Task.CompletedTask;
    }

    public static async Task Should_report_alias_that_is_not_a_constant()
    {
      const string Source = """
        NuruApp app = NuruApp.CreateBuilder()
          .AddTypeConverter(new Gen76ComputedConverter())
          .Map("computed {at:computedalias}").WithHandler((Gen76Point at) => at.X).AsQuery().Done()
          .Build();

        return await app.RunAsync(args);

        public sealed class Gen76ComputedConverter : IRouteTypeConverter
        {
          public Type TargetType => typeof(Gen76Point);
          public string? ConstraintAlias => string.Concat("computed", "alias");

          public bool TryConvert(string value, out object? result)
          {
            result = new Gen76Point(0, 0);
            return true;
          }
        }

        public readonly record struct Gen76Point(int X, int Y);
        """;

      CompileResult compileResult = Compile(Source);
      Diagnostic[] s010 = S010(compileResult);

      s010.Length.ShouldBe(1, Describe(s010));
      s010[0].GetMessage(null).ShouldContain("'computedalias'");

      ShouldCompileGeneratedCode(compileResult);

      await Task.CompletedTask;
    }
  }
}
