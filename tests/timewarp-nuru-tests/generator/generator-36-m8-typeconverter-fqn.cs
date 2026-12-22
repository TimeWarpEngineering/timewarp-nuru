#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-012 (M8): DispatchAddTypeConverter's fallback (when
// GetSymbolInfo(objectCreation.Type) does not resolve a symbol) must try SemanticModel.
// GetTypeInfo() before giving up, and — if the type is genuinely unresolvable — must emit
// NURU_S009 rather than fall back to unqualified syntax text (objectCreation.Type.ToString()),
// which would emit a broken, namespace-less type name into generated code.
#endregion

#region Design
// A converter type reachable only by a qualified name with no using is emitted fully qualified (global::...), not as raw syntax text.
// A converter type that cannot be resolved at all produces NURU_S009 and must never leak an unqualified or broken type name into generated code.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen36TypeConverterFqn
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class TypeConverterFqnTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TypeConverterFqnTests>();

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
        assemblyName: "TypeConverterFqnRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_emit_fully_qualified_converter_type_name()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder(args)
          .AddTypeConverter(new Gen36Converters.EmailConverter())
          .Map("m8-typeconverter-fqn {value:email}")
            .WithHandler((EmailAddress value) => value.ToString())
            .AsQuery()
          .Done()
          .Build();

        return await app.RunAsync(args);

        public record EmailAddress(string Value)
        {
          public override string ToString() => Value;
        }

        namespace Gen36Converters
        {
          public class EmailConverter : IRouteTypeConverter
          {
            public Type TargetType => typeof(EmailAddress);
            public string? ConstraintAlias => "email";

            public bool TryConvert(string value, out object? result)
            {
              result = new EmailAddress(value);
              return true;
            }
          }
        }
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] s009 = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_S009")];
      s009.ShouldBeEmpty();

      string generatedSource = string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

      generatedSource.ShouldContain("new global::Gen36Converters.EmailConverter()");

      await Task.CompletedTask;
    }

    public static async Task Should_emit_diagnostic_for_unresolvable_converter_type()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder(args)
          .AddTypeConverter(new Gen36DoesNotExist.MissingConverter())
          .Map("m8-typeconverter-unresolvable {value}")
            .WithHandler((string value) => value)
            .AsQuery()
          .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      Diagnostic[] s009 = [.. generatorDriverRunResult.Diagnostics.Where(diagnostic => diagnostic.Id == "NURU_S009")];
      s009.Length.ShouldBe(1);

      string generatedSource = string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

      generatedSource.ShouldNotContain("MissingConverter");

      await Task.CompletedTask;
    }
  }
}
