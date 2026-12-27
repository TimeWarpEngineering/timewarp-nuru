#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// A non-constant command must raise a diagnostic even when an earlier route also failed.
// This test also pins the fix for a related bug uncovered while writing it: an uncaught
// exception from ANY Dispatch* method (not just WithExample) aborts the whole Build() chain
// before .Build() itself is ever dispatched, so AppExtractor.ExtractFromBuildCall's "no model
// produced" fallback used to return ExtractionResult.Empty - silently discarding every
// diagnostic collected so far (including NURU_S999 here, and NURU_H005 from the sibling route
// below). The app then compiled with NO error/warning but crashed at runtime with
// "RunAsync was not intercepted" since no interceptor was ever emitted. Fixed by returning
// ExtractionResult.Failure(result.Diagnostics) instead - CreateGeneratorModelWithValidation
// (nuru-generator.cs) already collects and reports diagnostics from null-Model results, so this
// was the one broken link. See app-extractor.cs "No model produced" for the fix.
#endregion

#region Design
// A route mismatch is caught locally before the WithExample throw aborts the rest of the chain, and that route's diagnostic must survive too.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen40WithExampleNonLiteralCommand
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class WithExampleNonLiteralCommandTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<WithExampleNonLiteralCommandTests>();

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
        assemblyName: "WithExampleNonLiteralCommandRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_emit_nuru_s999_for_non_constant_example_command()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp.CreateBuilder()
          .Map("greet").WithHandler((string name) => $"Hello {name}").AsCommand().Done()
          .Map("status").WithHandler(() => "OK").WithExample(SomeHelper.ExampleCommand).AsCommand().Done()
          .Build();

        static class SomeHelper
        {
          public static string ExampleCommand => "status --verbose";
        }
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] s999Diagnostics = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_S999")];
      s999Diagnostics.Length.ShouldBe(1);
      string message = s999Diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
      message.ShouldContain("WithExample");
      message.ShouldContain("compile-time constant string");

      Diagnostic[] h005Diagnostics = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_H005")];
      h005Diagnostics.Length.ShouldBe(1);

      await Task.CompletedTask;
    }
  }
}
