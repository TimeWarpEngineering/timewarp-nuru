#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-012 (M8): isRepeated must be decided via ITypeSymbol
// inspection (endpoint-extractor.cs), not typeName.Contains("IList")/Contains("IEnumerable").
// A user-defined interface like IListManager (starts with "IList" but implements no
// collection interface) was previously misclassified as a repeated option.
#endregion

#region Design
// A real repeated option makes the emitter generate a list accumulator, but a service interface such as IListManager must not trigger the repeated-option path.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen34IListManagerRepeated
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class IListManagerRepeatedTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<IListManagerRepeatedTests>();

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
        assemblyName: "IListManagerRepeatedRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_not_treat_user_ilistmanager_as_repeated()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder(args)
          .Map<Gen34App.IListManagerCommand>()
          .Build();

        return await app.RunAsync(args);

        namespace Gen34App
        {
          public interface IListManager
          {
            void Manage();
          }

          [NuruRoute("m8-ilistmanager", Description = "454-012 IListManager repro")]
          public sealed class IListManagerCommand : ICommand<Unit>
          {
            [Option("manager", Description = "User type that is NOT a collection")]
            public IListManager? Manager { get; set; }

            [Option("tags", Description = "A real repeated option")]
            public string[] Tags { get; set; } = [];

            public sealed class Handler : IRequestHandler<IListManagerCommand, Unit>
            {
              public ValueTask<Unit> Handle(IListManagerCommand command, CancellationToken ct) => Unit.ValueTask;
            }
          }
        }
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] errors = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      errors.ShouldBeEmpty();

      string generatedSource = string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

      generatedSource.ShouldContain("tags_list");

      generatedSource.ShouldNotContain("manager_list");

      await Task.CompletedTask;
    }
  }
}
