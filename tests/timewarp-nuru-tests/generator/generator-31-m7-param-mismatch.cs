#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-011 (M7): Handler parameter mismatch on .Done()
// should emit NURU_H005 diagnostic and skip the bad route, allowing sibling routes
// to still be generated. Previously this threw InvalidOperationException and crashed
// the generator host.
#endregion

#region Design
// The available-segments list of NURU_H005 must contain the intact segment name greet. This guards against a double-join defect that re-joined an
// already-joined string as IEnumerable<char> into g, r, e, e, t.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen31ParamMismatch
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class ParamMismatchTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ParamMismatchTests>();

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
        assemblyName: "ParamMismatchRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_emit_h005_and_keep_sibling_route()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp.CreateBuilder(args)
          .Map("greet {name}").WithHandler((string missing, string name) => $"{missing} {name}").AsCommand().Done()
          .Map("status").WithHandler(() => "OK").AsCommand().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] diagnostics = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_H005")];
      diagnostics.Length.ShouldBe(1);
      string message = diagnostics[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture);
      message.ShouldContain("Handler parameter 'missing'");
      message.ShouldContain("greet");
      message.ShouldNotContain("g, r, e, e, t");

      await Task.CompletedTask;
    }
  }
}
