#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 545: an endpoint handler constructor that injects ILogger<T> gets a NullLogger when the app
// configures no logging, and NURU_H007 did not warn for it (541 covered only behaviors and delegate
// handlers). nuru search lost every warning and error that way. A registered service's constructor
// logger was worse: it was a NullLogger even with AddLogging, and never warned. These tests check that
// H007 fires for endpoint and service constructor loggers without AddLogging, stays quiet once logging
// is configured, and that a service logger then comes from the AddLogging factory. An endpoint
// constructor IOptions<T> binds from configuration; IOptionsSnapshot<T> reports NURU050.
#endregion

#region Design
// Roslyn-hosted like generator-67, so the CI multi-mode assembly excludes it (CS0433) and it runs
// standalone. Assertions read the generator diagnostics and the generated resolution expression.
// The analyzers assembly shares parsing types with timewarp-nuru (CS0433); a real app loads it as an analyzer, not as a reference.
// The service field reads the running app's factory, which the app passes in; with nothing reading configuration it is null.
// UseTelemetry() logs through app.LoggerFactory, which the app passes to EnsureServicesInitialized; the service logger falls back to a NullLogger when telemetry is off at runtime.
// Without a generated mediator the handler is constructed in the route method, and the options section key strips the Options suffix.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen69EndpointConstructorLoggerWarning
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class EndpointConstructorLoggerWarningTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<EndpointConstructorLoggerWarningTests>();

    private sealed record GeneratorRun(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileErrors,
      string GeneratedSource);

    private const string Endpoint = """
      [NuruRoute("gen69-work")]
      public sealed class Gen69WorkCommand : ICommand<Unit>
      {
        public sealed class Handler(ILogger<Gen69WorkCommand> logger) : IRequestHandler<Gen69WorkCommand, Unit>
        {
          public ValueTask<Unit> Handle(Gen69WorkCommand request, CancellationToken cancellationToken)
          {
            _ = logger;
            return ValueTask.FromResult(Unit.Value);
          }
        }
      }
      """;

    private static GeneratorRun Run(string source)
    {
      CSharpParseOptions cSharpParseOptions = CSharpParseOptions.Default
        .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "TimeWarp.Nuru.Generated")]);
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, cSharpParseOptions, path: "app.cs");

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        if (Path.GetFileNameWithoutExtension(path) == "TimeWarp.Nuru.Analyzers")
          continue;
        references.Add(MetadataReference.CreateFromFile(path));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen69App",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      string generated = string.Join("\n", outputCompilation.SyntaxTrees.Where(eachSyntaxTree => eachSyntaxTree != syntaxTree).Select(static eachSyntaxTree => eachSyntaxTree.ToString()));
      ImmutableArray<Diagnostic> errors = [.. outputCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      return new GeneratorRun(generatorDiagnostics, errors, generated);
    }

    private static string Describe(IEnumerable<Diagnostic> diagnostics) =>
      string.Join("\n", diagnostics.Select(static diagnostic => diagnostic.ToString()));

    public static async Task Should_warn_for_endpoint_constructor_logger_without_logging()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<Gen69WorkCommand>()
          .Build();
        return await app.RunAsync([]);

        """ + Endpoint;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("NullLoggerFactory.Instance.CreateLogger<global::Gen69WorkCommand>()");
      Diagnostic[] h007 = [.. generatorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "NURU_H007")];
      h007.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      h007[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("Gen69WorkCommand");

      await Task.CompletedTask;
    }

    public static async Task Should_not_warn_for_endpoint_constructor_logger_with_add_logging()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning)))
          .Map<Gen69WorkCommand>()
          .Build();
        return await app.RunAsync([]);

        """ + Endpoint;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("__loggerFactory.CreateLogger<global::Gen69WorkCommand>()");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    private const string Service = """
      public sealed class Gen69Service(ILogger<Gen69Service> logger)
      {
        public ILogger Logger { get; } = logger;
      }

      [NuruRoute("gen69-service")]
      public sealed class Gen69ServiceQuery : IQuery<Unit>
      {
        public sealed class Handler(Gen69Service service) : IRequestHandler<Gen69ServiceQuery, Unit>
        {
          public ValueTask<Unit> Handle(Gen69ServiceQuery request, CancellationToken cancellationToken)
          {
            _ = service;
            return ValueTask.FromResult(Unit.Value);
          }
        }
      }
      """;

    public static async Task Should_warn_for_service_constructor_logger_without_logging()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddSingleton<Gen69Service>())
          .Map<Gen69ServiceQuery>()
          .Build();
        return await app.RunAsync([]);

        """ + Service;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      Diagnostic[] h007 = [.. generatorRun.GeneratorDiagnostics.Where(static diagnostic => diagnostic.Id == "NURU_H007")];
      h007.Length.ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
      h007[0].GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("Gen69Service");

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_service_constructor_logger_from_add_logging_factory()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services =>
          {
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
            services.AddSingleton<Gen69Service>();
          })
          .Map<Gen69ServiceQuery>()
          .Build();
        return await app.RunAsync([]);

        """ + Service;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("EnsureServicesInitialized(app, null, __loggerFactory);");
      generatorRun.GeneratedSource.ShouldContain("__fw_ILogger_Gen69Service = (__nuruLoggerFactory?.CreateLogger<global::Gen69Service>()");
      generatorRun.GeneratedSource.ShouldNotContain("NullLoggerFactory.Instance.CreateLogger<global::Gen69Service>()");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_service_constructor_logger_from_telemetry_factory()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .UseTelemetry()
          .ConfigureServices(services => services.AddSingleton<Gen69Service>())
          .Map<Gen69ServiceQuery>()
          .Build();
        return await app.RunAsync([]);

        """ + Service;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("EnsureServicesInitialized(app, null, app.LoggerFactory);");
      generatorRun.GeneratedSource.ShouldContain("__fw_ILogger_Gen69Service = (__nuruLoggerFactory?.CreateLogger<global::Gen69Service>()");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_bind_endpoint_constructor_ioptions_in_generated_source()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Options;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<Gen69OptionsCommand>()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen69Options
        {
          public string Host { get; set; } = "localhost";
        }

        [NuruRoute("gen69-options")]
        public sealed class Gen69OptionsCommand : ICommand<Unit>
        {
          public sealed class Handler(IOptions<Gen69Options> options) : IRequestHandler<Gen69OptionsCommand, Unit>
          {
            public ValueTask<Unit> Handle(Gen69OptionsCommand request, CancellationToken cancellationToken)
            {
              _ = options;
              return ValueTask.FromResult(Unit.Value);
            }
          }
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratedSource.ShouldContain("GetSection(\"Gen69\")");
      generatorRun.GeneratedSource.ShouldContain("Options.Create(");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU050").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_report_nuru050_for_endpoint_constructor_options_snapshot()
    {
      const string Source = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Options;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<Gen69SnapshotCommand>()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen69SnapshotOptions
        {
          public string Host { get; set; } = "localhost";
        }

        [NuruRoute("gen69-snapshot")]
        public sealed class Gen69SnapshotCommand : ICommand<Unit>
        {
          public sealed class Handler(IOptionsSnapshot<Gen69SnapshotOptions> options) : IRequestHandler<Gen69SnapshotCommand, Unit>
          {
            public ValueTask<Unit> Handle(Gen69SnapshotCommand request, CancellationToken cancellationToken)
            {
              _ = options;
              return ValueTask.FromResult(Unit.Value);
            }
          }
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU050").ShouldBeTrue(Describe(generatorRun.GeneratorDiagnostics));
      generatorRun.GeneratedSource.ShouldNotContain("GetSection(\"Gen69Snapshot\")");

      await Task.CompletedTask;
    }
  }
}
