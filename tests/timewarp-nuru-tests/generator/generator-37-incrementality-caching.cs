#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Cacheability test for kanban 454-010 (M4/M5 + Location-stripping): prove the heavy
// emit stage no longer re-runs on every keystroke.
//
// The generator pipeline is instrumented with WithTrackingName markers:
//   - "NuruGeneratorModel" — the equatable GeneratorModel that feeds emit.
//   - "NuruEnumInfo"       — the precomputed, equatable enum member set (replaces the
//                            live Compilation that used to force emit every edit).
//
// This hosts NuruGenerator in a CSharpGeneratorDriver with
// trackIncrementalGeneratorSteps enabled, runs it twice over a two-file compilation
// (A = a Nuru app with an enum route parameter, B = unrelated code), edits ONLY the
// unrelated file B between runs (or re-parses the app file unchanged), and asserts every output of those two steps is
// Cached or Unchanged. These steps used to report Modified/New on every edit
// because the model carried ImmutableArray reference-equality (M5), a raw
// CompilationProvider (M4), and live Roslyn Location objects.
//
// Task 482-008 extends this to an app whose ConfigureServices calls an opaque AddX
// extension (NURU052). ExtensionMethodCall used to carry a live Roslyn Location, so any
// such app missed the emit cache on every edit.
//
// CI cannot observe this via generated output (the output is identical either way);
// only the step-reason assert catches a caching regression.
#endregion

#region Design
// Run 1 populates the incremental caches. Run 2 edits only unrelated code with no Nuru surface, so the app in the other tree is byte-identical and must hit the cache.
// The enum-binding app exercises the enum resolution path, and an opaque AddX that mutates static state is recorded as an ExtensionMethodCall (NURU052).
// A fresh tree with identical text differs only in live Roslyn objects, which must not defeat caching.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen37IncrementalityCaching
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class IncrementalityCachingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<IncrementalityCachingTests>();

    private const string AppSource = """
      using TimeWarp.Nuru;

      NuruApp app = NuruApp.CreateBuilder()
        .Map("deploy {env}").WithHandler((DeployEnv env) => $"deploy {env}").AsCommand().Done()
        .Build();
      return await app.RunAsync([]);

      enum DeployEnv { Dev, Staging, Prod }
      """;

    private static string UnrelatedSource(string marker) => $$"""
      namespace Unrelated
      {
        public static class Helper
        {
          public static string Tag => "{{marker}}";
        }
      }
      """;

    private const string OpaqueAddXAppSource = """
      using TimeWarp.Nuru;
      using Microsoft.Extensions.DependencyInjection;

      NuruApp app = NuruApp.CreateBuilder()
        .ConfigureServices(static services => services.AddGen37Opaque())
        .Map("gen37-opaque").WithHandler(static () => "ok").AsQuery().Done()
        .Build();
      return await app.RunAsync([]);

      public interface IGen37Opaque { }
      public sealed class Gen37Opaque : IGen37Opaque { }

      public static class Gen37OpaqueExtensions
      {
        public static bool Enabled;

        public static IServiceCollection AddGen37Opaque(this IServiceCollection services)
        {
          Enabled = true;
          services.AddSingleton<IGen37Opaque, Gen37Opaque>();
          return services;
        }
      }
      """;

    private static List<MetadataReference> BuildReferences()
    {
      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        references.Add(MetadataReference.CreateFromFile(path));
      }

      return references;
    }

    private static CSharpGeneratorDriver CreateTrackingDriver() =>
      CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        driverOptions: new GeneratorDriverOptions(
          IncrementalGeneratorOutputKind.None,
          trackIncrementalGeneratorSteps: true));

    public static async Task Model_and_enum_info_cache_on_unrelated_edit()
    {
      SyntaxTree appSyntaxTree = CSharpSyntaxTree.ParseText(AppSource);
      SyntaxTree unrelatedV1SyntaxTree = CSharpSyntaxTree.ParseText(UnrelatedSource("v1"));

      CSharpCompilation compilation1CSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruIncrementalRepro",
        syntaxTrees: [appSyntaxTree, unrelatedV1SyntaxTree],
        references: BuildReferences(),
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));
      AssertNoCompileErrors(compilation1CSharpCompilation);

      GeneratorDriver generatorDriver = CreateTrackingDriver();

      generatorDriver = generatorDriver.RunGenerators(compilation1CSharpCompilation);

      SyntaxTree unrelatedV2SyntaxTree = CSharpSyntaxTree.ParseText(UnrelatedSource("v2"));
      Compilation compilation2Compilation = compilation1CSharpCompilation.ReplaceSyntaxTree(unrelatedV1SyntaxTree, unrelatedV2SyntaxTree);
      generatorDriver = generatorDriver.RunGenerators(compilation2Compilation);

      GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results[0];
      generatorRunResult.Exception.ShouldBeNull();
      generatorRunResult.GeneratedSources.ShouldNotBeEmpty();

      AssertStepsCachedOrUnchanged(generatorRunResult, "NuruGeneratorModel");
      AssertStepsCachedOrUnchanged(generatorRunResult, "NuruEnumInfo");

      await Task.CompletedTask;
    }

    public static async Task Model_caches_when_app_file_is_reparsed_unchanged()
    {
      SyntaxTree unrelatedSyntaxTree = CSharpSyntaxTree.ParseText(UnrelatedSource("stable"));
      SyntaxTree appV1SyntaxTree = CSharpSyntaxTree.ParseText(AppSource);

      CSharpCompilation compilation1CSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruIncrementalReproCosmetic",
        syntaxTrees: [appV1SyntaxTree, unrelatedSyntaxTree],
        references: BuildReferences(),
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));
      AssertNoCompileErrors(compilation1CSharpCompilation);

      GeneratorDriver generatorDriver = CreateTrackingDriver();
      generatorDriver = generatorDriver.RunGenerators(compilation1CSharpCompilation);

      SyntaxTree appV2SyntaxTree = CSharpSyntaxTree.ParseText(AppSource);
      Compilation compilation2Compilation = compilation1CSharpCompilation.ReplaceSyntaxTree(appV1SyntaxTree, appV2SyntaxTree);
      generatorDriver = generatorDriver.RunGenerators(compilation2Compilation);

      GeneratorRunResult generatorRunResult = generatorDriver.GetRunResult().Results[0];
      generatorRunResult.Exception.ShouldBeNull();
      generatorRunResult.GeneratedSources.ShouldNotBeEmpty();

      AssertStepsCachedOrUnchanged(generatorRunResult, "NuruGeneratorModel");
      AssertStepsCachedOrUnchanged(generatorRunResult, "NuruEnumInfo");

      await Task.CompletedTask;
    }

    public static async Task Model_caches_with_opaque_extension_call_when_reparsed_unchanged()
    {
      const string AppPath = "gen37-opaque-app.cs";
      SyntaxTree unrelatedSyntaxTree = CSharpSyntaxTree.ParseText(UnrelatedSource("stable"));
      SyntaxTree appV1SyntaxTree = CSharpSyntaxTree.ParseText(OpaqueAddXAppSource, path: AppPath);

      CSharpCompilation compilation1CSharpCompilation = CSharpCompilation.Create(
        assemblyName: "NuruIncrementalReproOpaqueAddX",
        syntaxTrees: [appV1SyntaxTree, unrelatedSyntaxTree],
        references: BuildReferences(),
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));
      AssertNoCompileErrors(compilation1CSharpCompilation);

      GeneratorDriver generatorDriver = CreateTrackingDriver();
      generatorDriver = generatorDriver.RunGenerators(compilation1CSharpCompilation);

      SyntaxTree appV2SyntaxTree = CSharpSyntaxTree.ParseText(OpaqueAddXAppSource, path: AppPath);
      Compilation compilation2Compilation = compilation1CSharpCompilation.ReplaceSyntaxTree(appV1SyntaxTree, appV2SyntaxTree);
      generatorDriver = generatorDriver.RunGenerators(compilation2Compilation);

      GeneratorDriverRunResult generatorDriverRunResult = generatorDriver.GetRunResult();
      GeneratorRunResult generatorRunResult = generatorDriverRunResult.Results[0];
      generatorRunResult.Exception.ShouldBeNull();
      generatorRunResult.GeneratedSources.ShouldNotBeEmpty();

      AssertStepsCachedOrUnchanged(generatorRunResult, "NuruGeneratorModel");

      Diagnostic? nuru052Diagnostic = generatorDriverRunResult.Diagnostics.FirstOrDefault(static diagnostic => diagnostic.Id == "NURU052");
      nuru052Diagnostic.ShouldNotBeNull(string.Join("\n", generatorDriverRunResult.Diagnostics));
      nuru052Diagnostic!.Location.IsInSource.ShouldBeTrue();
      nuru052Diagnostic.Location.SourceTree!.FilePath.ShouldBe(AppPath);
      Microsoft.CodeAnalysis.Text.SourceText sourceText = await nuru052Diagnostic.Location.SourceTree.GetTextAsync();
      sourceText.ToString(nuru052Diagnostic.Location.SourceSpan).ShouldContain("AddGen37Opaque");
    }

    private static void AssertNoCompileErrors(Compilation compilation)
    {
      string errors = string.Join("\n", compilation.GetDiagnostics()
        .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
      errors.ShouldBe(string.Empty);
    }

    private static void AssertStepsCachedOrUnchanged(GeneratorRunResult generatorRunResult, string trackingName)
    {
      generatorRunResult.TrackedSteps.ContainsKey(trackingName).ShouldBeTrue();

      List<string> offenders = [];
      foreach (IncrementalGeneratorRunStep incrementalGeneratorRunStep in generatorRunResult.TrackedSteps[trackingName])
      {
        foreach ((object Value, IncrementalStepRunReason Reason) output in incrementalGeneratorRunStep.Outputs)
        {
          if (output.Reason is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
            offenders.Add($"{trackingName} -> {output.Reason}");
        }
      }

      string.Join(", ", offenders).ShouldBe(string.Empty);
    }
  }
}
