#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Pins NURU_H009: an [Operation] endpoint whose constructor cannot be called or bound reports its own reason,
// and optional constructor parameters compile.
#endregion

#region Design
// CS9137 is this harness: it does not enable the interceptors feature.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen55MissingOperationHandlerConstructors
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.Diagnostics;
  using System.Collections.Generic;
  using System.Globalization;
  using System.Linq;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class MissingOperationHandlerConstructorTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MissingOperationHandlerConstructorTests>();

    private static GeneratorDriverRunResult RunNuruGenerator(
      string source,
      IReadOnlyDictionary<string, string>? config = null,
      string assemblyName = "NuruH008MissingHandler")
    {
      CSharpGeneratorDriver cSharpGeneratorDriver = CreateDriver(source, config, assemblyName, out CSharpCompilation cSharpCompilation);
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    private static CSharpCompilation UpdateCompilation(
      string source,
      IReadOnlyDictionary<string, string>? config,
      out string generated,
      out IEnumerable<Diagnostic> diagnostics)
    {
      CSharpGeneratorDriver cSharpGeneratorDriver = CreateDriver(source, config, "NuruMediatorDispatch", out CSharpCompilation cSharpCompilation);
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(
        cSharpCompilation,
        out Compilation updatedCompilation,
        out System.Collections.Immutable.ImmutableArray<Diagnostic> generatorDiagnostics);
      generated = string.Join(
        "\n",
        ranGeneratorDriver.GetRunResult().Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
      diagnostics = generatorDiagnostics.Concat(updatedCompilation.GetDiagnostics());
      return (CSharpCompilation)updatedCompilation;
    }

    private static CSharpGeneratorDriver CreateDriver(
      string source,
      IReadOnlyDictionary<string, string>? config,
      string assemblyName,
      out CSharpCompilation cSharpCompilation)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);
      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        if (path.Length > 0)
          references.Add(MetadataReference.CreateFromFile(path));
      }

      cSharpCompilation = CSharpCompilation.Create(
        assemblyName: assemblyName,
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      if (config is null)
        return cSharpGeneratorDriver;

      return (CSharpGeneratorDriver)cSharpGeneratorDriver.WithUpdatedAnalyzerConfigOptions(new MapConfig(config));
    }

    private sealed class MapConfig : AnalyzerConfigOptionsProvider
    {
      private readonly MapOptions OptionsMapOptions;

      public MapConfig(IReadOnlyDictionary<string, string> values)
      {
        OptionsMapOptions = new MapOptions(values);
      }

      public override AnalyzerConfigOptions GlobalOptions => OptionsMapOptions;

      public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => OptionsMapOptions;

      public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => OptionsMapOptions;

      private sealed class MapOptions : AnalyzerConfigOptions
      {
        private readonly IReadOnlyDictionary<string, string> Values;

        public MapOptions(IReadOnlyDictionary<string, string> values)
        {
          Values = values;
        }

        public override bool TryGetValue(string key, out string value) =>
          Values.TryGetValue(key, out value!);
      }
    }

    private static string GeneratedText(GeneratorDriverRunResult generatorDriverRunResult) =>
      string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    public static async Task Should_report_nuru_h009_when_the_endpoint_has_no_callable_constructor()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508badctor")]
        public sealed class T508BadCtorQuery : IQuery<string>
        {
          private T508BadCtorQuery()
          {
          }

          public T508BadCtorQuery(string missing)
          {
            _ = missing;
          }

          public string Name { get; set; } = "a";
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      Diagnostic diagnostic = generatorDriverRunResult.Diagnostics
        .Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .First(eachDiagnostic => eachDiagnostic.Id == "NURU_H009");
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("no accessible parameterless constructor");
      GeneratedText(generatorDriverRunResult).ShouldNotContain("T508BadCtorQuery __command");
      await Task.CompletedTask;
    }

    public static async Task Should_compile_an_external_handler_with_a_behavior_when_no_generated_mediator_exists()
    {
      const string Source = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .AddBehavior(typeof(T508LambdaBehavior))
          .Map<T508LambdaCommand>()
          .Build();

        app.RunAsync([]);

        public sealed class T508LambdaBehavior : INuruBehavior
        {
          public async ValueTask HandleAsync(BehaviorContext context, Func<ValueTask> proceed) => await proceed();
        }

        [Operation("t508lambda")]
        public sealed class T508LambdaCommand : ICommand<string>
        {
          public string Name { get; set; } = "ada";
        }

        public sealed class T508LambdaHandler : IRequestHandler<T508LambdaCommand, string>
        {
          public ValueTask<string> Handle(T508LambdaCommand command, CancellationToken cancellationToken) =>
            ValueTask.FromResult(command.Name);
        }
        """;

      Dictionary<string, string> config = new()
      {
        ["build_property.TimeWarpMediatorGenerator"] = "false"
      };
      UpdateCompilation(Source, config, out string generated, out IEnumerable<Diagnostic> diagnostics);
      generated.ShouldContain("The TimeWarp.Mediator generated mediator is not available in this compilation.");
      generated.ShouldNotContain("IMediator __mediator = __GetMediator()");
      List<Diagnostic> errors =
      [
        .. diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.Id != "CS9137")
      ];
      string.Join("\n", errors.Select(diagnostic => diagnostic.ToString())).ShouldBe(string.Empty);
      await Task.CompletedTask;
    }

    public static async Task Should_report_nuru_h009_when_a_constructor_parameter_is_not_bound()
    {
      const string Source = """
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("t508hidden")]
        public sealed record T508HiddenCtorQuery([property: Option("name")] string Name, int Hidden) : IQuery<string>;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<T508HiddenCtorQuery>()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      generatorDriverRunResult.Diagnostics
        .Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .Any(diagnostic => diagnostic.Id == "NURU_H009")
        .ShouldBeTrue();
      GeneratedText(generatorDriverRunResult).ShouldNotContain("T508HiddenCtorQuery __command");
      await Task.CompletedTask;
    }

    public static async Task Should_accept_a_constructor_whose_parameters_are_all_optional()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("t508optctor")]
        public sealed class T508OptionalCtorQuery : IQuery<string>
        {
          public T508OptionalCtorQuery(int seed = 1)
          {
            Seed = seed;
          }

          public int Seed { get; }

          [Option("name")]
          public string Name { get; set; } = "a";

          public sealed class Handler : IRequestHandler<T508OptionalCtorQuery, string>
          {
            public ValueTask<string> Handle(T508OptionalCtorQuery query, CancellationToken cancellationToken) =>
              ValueTask.FromResult(query.Name);
          }
        }

        NuruApp app = NuruApp.CreateBuilder()
          .Map<T508OptionalCtorQuery>()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      generatorDriverRunResult.Diagnostics
        .Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .Any(diagnostic => diagnostic.Id == "NURU_H009")
        .ShouldBeFalse();
      GeneratedText(generatorDriverRunResult).ShouldContain("T508OptionalCtorQuery __command = new()");
      await Task.CompletedTask;
    }

    public static async Task Should_give_an_abstract_endpoint_its_own_nuru_h009_reason()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508abstract")]
        public abstract class T508AbstractQuery : IQuery<string>
        {
          public string Name { get; set; } = "a";
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      Diagnostic diagnostic = generatorDriverRunResult.Diagnostics
        .Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .First(eachDiagnostic => eachDiagnostic.Id == "NURU_H009");
      diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("it is abstract");
      await Task.CompletedTask;
    }
  }
}
