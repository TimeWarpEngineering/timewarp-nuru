#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-011 (M9): Unrelated fluent calls on non-Nuru types
// (e.g., x.WithDescription("...")) must be ignored, not turned into NURU_S999.
// The IsDslBuilderMethod guard prevents unrelated builder methods from being dispatched.
#endregion

#region Design
// Fluent calls unrelated to Nuru must not produce NURU_S999 (unrecognized DSL method).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen32UnrelatedFluent
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class UnrelatedFluentTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<UnrelatedFluentTests>();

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
        assemblyName: "UnrelatedFluentRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_ignore_unrelated_fluent_calls()
    {
      const string Source = """
        using TimeWarp.Nuru;

        var x = new object();

        // These are NOT Nuru DSL calls — should be silently ignored
        x.WithDescription("ignored");
        x.WithAlias("ignored");
        x.WithGroupPrefix("ignored");

        NuruApp.CreateBuilder(args)
          .Map("status").WithHandler(() => "OK").AsCommand().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_S999").ShouldBeFalse();

      await Task.CompletedTask;
    }
  }
}
