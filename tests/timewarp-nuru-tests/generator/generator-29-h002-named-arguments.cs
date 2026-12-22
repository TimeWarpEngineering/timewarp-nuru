#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-004: the NURU_H002 closure detector walked every
// IdentifierNameSyntax in a handler lambda but did not skip the name of a NameColon
// (named argument) or NameEquals (anonymous type member / attribute argument). In
// `(string name) => Console.WriteLine(format: name)` the identifier `format` resolves
// to WriteLine's parameter symbol, which the detector treated as a captured outer
// variable -> false NURU_H002 (Error severity) on valid code, blocking the build.
// Property-pattern names (`s is { Length: > 0 }`) hit the same hole via NameColon.
//
// Runs NuruGenerator in a CSharpGeneratorDriver (standalone CI phase; see
// generator-28 for why this cannot compile into the multi-mode assembly).
#endregion

#region Design
// A named argument, a property-pattern name (NameColon) or an anonymous-type member name (NameEquals) is not a closure capture and must not report NURU_H002.
// A genuine capture must still be reported. The captured identifier is nested in an expression because DetectClosures walks
// Body.DescendantNodes(), which misses a body that is a lone identifier; that false negative is known.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen29H002NamedArguments
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class H002NamedArgumentTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<H002NamedArgumentTests>();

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
        assemblyName: "H002Repro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_not_report_H002_for_named_argument()
    {
      const string Source = """
        using System;
        using TimeWarp.Nuru;

        NuruApp.CreateBuilder(args)
          .Map("show {name}").WithHandler((string name) => Console.WriteLine(format: name)).AsCommand().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_H002")
        .ShouldBeFalse("named argument 'format:' is not a closure");

      await Task.CompletedTask;
    }

    public static async Task Should_not_report_H002_for_property_pattern()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp.CreateBuilder(args)
          .Map("check {value}").WithHandler((string value) => value is { Length: > 3 } ? "long" : "short").AsQuery().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_H002")
        .ShouldBeFalse("property pattern name 'Length' is not a closure");

      await Task.CompletedTask;
    }

    public static async Task Should_not_report_H002_for_anonymous_type_member()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp.CreateBuilder(args)
          .Map("tag {name}").WithHandler((string name) => new { Tag = name }.ToString()).AsQuery().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_H002")
        .ShouldBeFalse("anonymous type member name 'Tag' is not a closure");

      await Task.CompletedTask;
    }

    public static async Task Should_still_report_H002_for_genuine_closure()
    {
      const string Source = """
        using TimeWarp.Nuru;

        string greeting = "hello";

        NuruApp.CreateBuilder(args)
          .Map("greet").WithHandler(() => greeting + "!").AsQuery().Done()
          .Build();
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_H002")
        .ShouldBeTrue("capturing the outer local 'greeting' is a real closure");

      await Task.CompletedTask;
    }
  }
}
