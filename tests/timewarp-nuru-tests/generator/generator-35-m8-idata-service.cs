#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-012 (M8): IsServiceType must be decided via the
// ITypeSymbol overload (TypeKind.Interface + known-service checks) at the two symbol-based
// call sites in handler-extractor.cs (ExtractFromMethodSymbol / ExtractFromMethodSymbolAsMethod),
// not the old "shortName[0]=='I' && char.IsUpper(shortName[1])" name heuristic.
// A user-defined service interface (IData) must still bind as service-provider injection,
// while an ordinary route parameter (string name) in the same handler must still bind
// as a route parameter.
#endregion

#region Design
// A service interface such as IData must not be misclassified as a route parameter; the route pattern has no {svc} segment.
// The service is bound from the statically resolved instance typed as the interface, while name stays a positional route argument.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen35IDataService
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class IDataServiceTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<IDataServiceTests>();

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
        assemblyName: "IDataServiceRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_bind_user_interface_as_service_and_keep_route_parameter()
    {
      const string Source = """
        using TimeWarp.Nuru;
        using Microsoft.Extensions.DependencyInjection;

        public interface IData
        {
          string Get();
        }

        public sealed class DataImpl : IData
        {
          public string Get() => "data";
        }

        NuruApp app = NuruApp.CreateBuilder(args)
          .ConfigureServices(services => services.AddSingleton<IData, DataImpl>())
          .Map("m8-idata {name}")
            .WithHandler((IData svc, string name) => $"{name}: {svc.Get()}")
            .AsQuery()
          .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] h005 = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_H005")];
      h005.ShouldBeEmpty();

      Diagnostic[] errors = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      errors.ShouldBeEmpty();

      string generatedSource = string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

      generatedSource.ShouldContain("global::IData __bound_svc = __Resolve__svc_DataImpl();");

      generatedSource.ShouldContain("string __bound_name = __positionalArgs_0[1];");

      await Task.CompletedTask;
    }
  }
}
