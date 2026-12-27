#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Pins NURU_H008: an [Operation] with no visible handler warns, builds, and exits 1 when invoked.
#endregion

#region Design
// TimeWarpMediatorAssembly is analyzer membership only; only the generator package sets TimeWarpMediatorGenerator, and only then is AddGeneratedMediator emitted.
// TimeWarp.Mediator registers concrete handlers, not handler interfaces, so there is no run-time probe; a handler the generator cannot see is not in the mediator graph either.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen55MissingOperationHandler
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.Diagnostics;
  using System.Collections.Generic;
  using System.Globalization;
  using System.Linq;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class MissingOperationHandlerTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<MissingOperationHandlerTests>();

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

    private static IEnumerable<Diagnostic> H008Diagnostics(GeneratorDriverRunResult generatorDriverRunResult) =>
      generatorDriverRunResult.Diagnostics
        .Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .Where(diagnostic => diagnostic.Id == "NURU_H008");

    private static bool HasH008(GeneratorDriverRunResult generatorDriverRunResult) =>
      H008Diagnostics(generatorDriverRunResult).Any();

    private static string GeneratedText(GeneratorDriverRunResult generatorDriverRunResult) =>
      string.Join("\n", generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.GeneratedSources).Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));

    public static async Task Should_emit_nuru_h008_when_an_operation_has_no_visible_handler()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508missing")]
        public sealed class T508MissingQuery : IQuery<string>
        {
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasH008(generatorDriverRunResult).ShouldBeTrue();
      Diagnostic diagnostic = H008Diagnostics(generatorDriverRunResult).First();
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Warning);
      diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldContain("exits 1");
      GeneratedText(generatorDriverRunResult).ShouldContain("No handler is registered for");
      await Task.CompletedTask;
    }

    public static async Task Should_skip_an_operation_that_is_not_a_mediator_message()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Nuru;

        [Operation("t508plain")]
        public sealed class T508PlainOperation
        {
          public string Name { get; set; } = "";
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      HasH008(generatorDriverRunResult).ShouldBeFalse();
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldNotContain("No handler is registered for");
      generated.ShouldNotContain("t508plain");
      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_nuru_h008_when_a_handler_is_visible()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508present")]
        public sealed class T508PresentQuery : IQuery<string>
        {
        }

        public sealed class T508PresentHandler : IRequestHandler<T508PresentQuery, string>
        {
          public ValueTask<string> Handle(T508PresentQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult("ok");
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      HasH008(RunNuruGenerator(Source)).ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task Should_skip_pattern_validation_when_the_operation_is_not_a_mediator_message()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Nuru;

        [Operation("plain-request")]
        public sealed class PlainRequest : TimeWarp.Mediator.IRequest<string> { }

        [Operation("not an endpoint")]
        public sealed class T508SpacedOperation
        {
          public string Name { get; set; } = "";
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      generatorDriverRunResult.Diagnostics.Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics))
        .Any(diagnostic => diagnostic.Id == "NURU_A001")
        .ShouldBeFalse();
      HasH008(generatorDriverRunResult).ShouldBeFalse();
      GeneratedText(generatorDriverRunResult).ShouldNotContain("plain-request");
      GeneratedText(generatorDriverRunResult).ShouldNotContain("not an endpoint");
      await Task.CompletedTask;
    }

    public static async Task Should_call_a_nested_handler_directly_when_no_generated_mediator_exists()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508off")]
        public sealed class T508OffQuery : IQuery<string>
        {
          public sealed class Handler : IRequestHandler<T508OffQuery, string>
          {
            public ValueTask<string> Handle(T508OffQuery query, CancellationToken cancellationToken) =>
              ValueTask.FromResult("ok");
          }
        }

        NuruApp app = NuruApp.CreateBuilder()
          .Map<T508OffQuery>()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        Source,
        new Dictionary<string, string> { ["build_property.TimeWarpMediatorGenerator"] = "false" });
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldContain("T508OffQuery.Handler");
      generated.ShouldContain("__handler.Handle(");
      generated.ShouldNotContain("__GetMediator");
      await Task.CompletedTask;
    }

    public static async Task Should_keep_get_mediator_when_direct_invoke_has_only_an_external_handler()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508directext")]
        public sealed class T508DirectExternal : ICommand<string>
        {
          public string Name { get; set; } = "ada";
        }

        public sealed class T508DirectExternalHandler : IRequestHandler<T508DirectExternal, string>
        {
          public ValueTask<string> Handle(T508DirectExternal command, CancellationToken cancellationToken) =>
            ValueTask.FromResult(command.Name);
        }

        NuruApp app = NuruApp.CreateBuilder()
          .UseDirectInvoke()
          .Map<T508DirectExternal>()
          .Build();

        app.RunAsync([]);
        """;

      Dictionary<string, string> config = new()
      {
        ["build_property.TimeWarpMediatorGenerator"] = "true"
      };
      UpdateCompilation(Source, config, out string generated, out IEnumerable<Diagnostic> diagnostics);
      generated.ShouldContain("private static global::TimeWarp.Mediator.IMediator __GetMediator()");
      generated.ShouldContain("__GetMediator()");
      diagnostics.Any(diagnostic =>
        diagnostic.Id == "CS0103" && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("__GetMediator", StringComparison.Ordinal))
        .ShouldBeFalse();
      await Task.CompletedTask;
    }

    private const string ExternalHandlerSource = """
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Contracts;
      using TimeWarp.Mediator;
      using TimeWarp.Nuru;

      [Operation("t566external")]
      public sealed class T566ExternalCommand : ICommand<string>
      {
        public string Name { get; set; } = "ada";
      }

      public sealed class T566ExternalHandler : IRequestHandler<T566ExternalCommand, string>
      {
        public ValueTask<string> Handle(T566ExternalCommand command, CancellationToken cancellationToken) =>
          ValueTask.FromResult(command.Name);
      }

      NuruApp app = NuruApp.CreateBuilder()
        .Map<T566ExternalCommand>()
        .Build();

      app.RunAsync([]);
      """;

    public static async Task Should_register_the_generated_mediator_from_the_default_namespace()
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        ExternalHandlerSource,
        new Dictionary<string, string> { ["build_property.TimeWarpMediatorGenerator"] = "true" });
      GeneratedText(generatorDriverRunResult).ShouldContain(
        "global::TimeWarp.Mediator.Generated.TimeWarpMediatorGeneratedServiceCollectionExtensions.AddGeneratedMediator(services);");
      await Task.CompletedTask;
    }

    public static async Task Should_register_the_generated_mediator_from_a_configured_namespace()
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        ExternalHandlerSource,
        new Dictionary<string, string>
        {
          ["build_property.TimeWarpMediatorGenerator"] = "true",
          ["build_property.TimeWarpMediatorNamespace"] = "Acme.Cli.Mediation"
        });
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldContain("global::Acme.Cli.Mediation.AcmeCliMediationServiceCollectionExtensions.AddGeneratedMediator(services);");
      generated.ShouldNotContain("TimeWarpMediatorGeneratedServiceCollectionExtensions");
      await Task.CompletedTask;
    }

    public static async Task Should_not_detect_a_generated_mediator_from_the_assembly_property_alone()
    {
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        ExternalHandlerSource,
        new Dictionary<string, string> { ["build_property.TimeWarpMediatorAssembly"] = "true" });
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldContain("The TimeWarp.Mediator generated mediator is not available in this compilation.");
      generated.ShouldNotContain("AddGeneratedMediator(services)");
      await Task.CompletedTask;
    }

    public static async Task Should_exit_1_without_a_send_when_the_generated_mediator_has_no_visible_handler()
    {
      const string Source = """
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t566handlerless")]
        public sealed class T566HandlerlessQuery : IQuery<string>
        {
        }

        NuruApp app = NuruApp.CreateBuilder()
          .Map<T566HandlerlessQuery>()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        Source,
        new Dictionary<string, string> { ["build_property.TimeWarpMediatorGenerator"] = "true" });
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldContain("No handler is registered for global::T566HandlerlessQuery.");
      generated.ShouldNotContain("GetService<global::TimeWarp.Mediator.IRequestHandler");
      generated.ShouldNotContain("await __mediator.Send(__command");
      await Task.CompletedTask;
    }

    public static async Task Should_exit_1_for_an_external_handler_when_no_generated_mediator_exists()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using TimeWarp.Contracts;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [Operation("t508nomediator")]
        public sealed class T508NoMediatorCommand : ICommand<string>
        {
          public string Name { get; set; } = "ada";
        }

        public sealed class T508NoMediatorHandler : IRequestHandler<T508NoMediatorCommand, string>
        {
          public ValueTask<string> Handle(T508NoMediatorCommand command, CancellationToken cancellationToken) =>
            ValueTask.FromResult(command.Name);
        }

        NuruApp app = NuruApp.CreateBuilder()
          .Map<T508NoMediatorCommand>()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(
        Source,
        new Dictionary<string, string> { ["build_property.TimeWarpMediatorGenerator"] = "false" });
      string generated = GeneratedText(generatorDriverRunResult);
      generated.ShouldContain("The TimeWarp.Mediator generated mediator is not available in this compilation.");
      generated.ShouldContain("return 1;");
      generated.ShouldNotContain("IMediator __mediator = __GetMediator()");
      await Task.CompletedTask;
    }
  }
}
