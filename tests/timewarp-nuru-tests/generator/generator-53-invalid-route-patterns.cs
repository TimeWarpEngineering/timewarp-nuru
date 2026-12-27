#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// A route pattern the parser rejects must report a NURU_P diagnostic and must not be
// emitted as a route. Before task 482-006 the generator dropped InvalidIdentifierError,
// InvalidModifierCombinationError, and AdjacentParametersError silently and registered
// the raw pattern as a single fallback literal route.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen53InvalidRoutePatterns
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using System.Globalization;
  using System.Linq;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class InvalidPatternTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<InvalidPatternTests>();

    private static GeneratorDriverRunResult RunNuruGenerator(string pattern)
    {
      string source = $$""""
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("""{{pattern}}""").WithHandler(() => "bad").AsCommand().Done()
          .Map("greet {name}").WithHandler((string name) => name).AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """";

      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruInvalidPatternRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    private static Diagnostic[] AllDiagnostics(GeneratorDriverRunResult generatorDriverRunResult) =>
      [.. generatorDriverRunResult.Diagnostics, .. generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics)];

    private static string GeneratedCode(GeneratorDriverRunResult generatorDriverRunResult) =>
      string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    private static void AssertDiagnosedAndNotEmitted(string pattern, string expectedId, string? messageFragment = null)
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(pattern);

      Diagnostic? diagnostic = AllDiagnostics(generatorDriverRunResult).FirstOrDefault(eachDiagnostic => eachDiagnostic.Id == expectedId);
      diagnostic.ShouldNotBeNull();
      diagnostic!.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.Descriptor.Category.ShouldBe("RoutePattern.Syntax");
      string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
      message.ShouldNotBeNullOrWhiteSpace();
      if (messageFragment is not null)
      {
        message.ShouldContain(messageFragment);
      }

      string generated = GeneratedCode(generatorDriverRunResult);
      generated.ShouldContain("// Route: greet {name}");
      generated.ShouldNotContain($"// Route: {pattern}");
    }

    public static async Task Should_suggest_a_single_pair_of_parameter_braces()
    {
      AssertDiagnosedAndNotEmitted("deploy <env>", "NURU_P001", "use curly braces: {env}");
      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_invalid_constraint_names()
    {
      AssertDiagnosedAndNotEmitted("use {value:not-a-type}", "NURU_P004", "Invalid type constraint 'not-a-type' - use a valid identifier");
      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_adjacent_parameters_and_not_emit_route()
    {
      AssertDiagnosedAndNotEmitted
      (
        "{a}{b}",
        "NURU_P010",
        "(e.g., '{a} {b}' rather than '{a}{b}')"
      );
      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_optional_catch_all_and_not_emit_route()
    {
      AssertDiagnosedAndNotEmitted("{*name?}", "NURU_P009");
      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_invalid_identifier_and_not_emit_route()
    {
      AssertDiagnosedAndNotEmitted("{my-param}", "NURU_P008");
      await Task.CompletedTask;
    }

    public static async Task Should_still_diagnose_unbalanced_brace_and_not_emit_route()
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator("greet {name");

      AllDiagnostics(generatorDriverRunResult).ShouldContain(diagnostic => diagnostic.Id.StartsWith("NURU_P", StringComparison.Ordinal));
      GeneratedCode(generatorDriverRunResult).ShouldNotContain("// Route: greet {name\n");
      await Task.CompletedTask;
    }

    public static async Task Should_still_diagnose_bad_option_and_not_emit_route()
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator("deploy --{x}");

      AllDiagnostics(generatorDriverRunResult).ShouldContain(diagnostic => diagnostic.Id.StartsWith("NURU_P", StringComparison.Ordinal));
      GeneratedCode(generatorDriverRunResult).ShouldNotContain("// Route: deploy --{x}");
      await Task.CompletedTask;
    }
  }
}
