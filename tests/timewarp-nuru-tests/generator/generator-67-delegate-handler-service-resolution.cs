#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp
#:package Microsoft.Extensions.Http

#region Purpose
// Task 681 checks delegate method visibility in the same generated compilation.
// Kanban 541: a delegate handler parameter resolves through the same service path as an endpoint
// handler constructor. ILogger<T> used to compile to `default!` with no diagnostic, so the handler
// threw on its first log call. These tests run the generator in-memory and check the generated
// resolution and diagnostics for each shape a delegate parameter can take.
#endregion

#region Design
// This Roslyn test runs standalone. See tests/ci-tests/Directory.Build.props for the multi-mode CS0433 conflict.
// Assertions read the generated source for the resolution expression; the end-to-end
// logging write through a delegate is covered by generator-66.
// The reference filter mirrors a consumer build, which loads TimeWarp.Nuru.Analyzers as an analyzer only.
// ILogger<ILoggerFactory> ends with ILoggerFactory but is a logger, so it gets CreateLogger<T>() and warns like any other category.
// A user interface whose name merely contains ILogger is an ordinary service, not a logger.
// UseTelemetry() logs through app.TelemetryLoggerFactory, so the logger is not a NullLogger.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen67DelegateHandlerServiceResolution
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class DelegateHandlerServiceResolutionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<DelegateHandlerServiceResolutionTests>();

    private sealed record GeneratorRun(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileErrors,
      string GeneratedSource);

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
        assemblyName: "Gen67App",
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

    public static async Task Should_reject_local_functions_before_checking_static_access()
    {
      foreach (string handler in new[] { "Local", "StaticLocal" })
      {
        GeneratorRun generatorRun = RunMethodGroup(handler);
        AssertInaccessible(generatorRun, $"Local function '{handler}'");
        generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H001").ShouldBeFalse();
      }

      await Task.CompletedTask;
    }

    public static async Task Should_reject_inaccessible_methods_and_containing_types()
    {
      foreach (string handler in new[] { "Private", "Entry.Private", "Hidden.Inner.Run", "FileHandlers.Run" })
      {
        AssertInaccessible(RunMethodGroup(handler), $"Method '{handler}'");
      }

      await Task.CompletedTask;
    }

    public static async Task Should_emit_accessible_nested_method()
    {
      GeneratorRun generatorRun = RunMethodGroup("Visible.Run");
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("Visible.Run(");

      await Task.CompletedTask;
    }

    private static void AssertInaccessible(GeneratorRun generatorRun, string expected)
    {
      Diagnostic diagnostic = generatorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "NURU_H004");
      diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
      diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain(expected);
      generatorRun.GeneratedSource.ShouldBeEmpty();
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
    }

    private static GeneratorRun RunMethodGroup(string handler) => Run($$"""
      using TimeWarp.Nuru;

      internal class Entry
      {
        public static async System.Threading.Tasks.Task<int> Main()
        {
          int Local() => 0;
          static int StaticLocal() => 0;
          NuruApp app = NuruApp.CreateBuilder()
            .Map("sample").WithHandler({{handler}}).AsCommand().Done()
            .Build();
          return await app.RunAsync([]);
        }

        private static int Private() => 0;
        private class Hidden
        {
          public class Inner { public static int Run() => 0; }
        }
        internal class Visible { internal static int Run() => 0; }
      }

      file class FileHandlers { public static int Run() => 0; }
      """);

    public static async Task Should_resolve_delegate_logger_from_add_logging_factory()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Information)))
          .Map("gen67-log").WithHandler((ILogger<Gen67Category> logger) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen67Category;
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = __loggerFactory.CreateLogger<global::Gen67Category>();");
      generatorRun.GeneratedSource.ShouldNotContain("not registered");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_use_null_logger_and_warn_without_logging()
    {
      const string Source = """
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen67-nolog").WithHandler((ILogger<Gen67Category> logger, ILoggerFactory factory) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen67Category;
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<global::Gen67Category>();");
      generatorRun.GeneratedSource.ShouldContain("factory = global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance;");
      generatorRun.GeneratorDiagnostics.Count(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_treat_logger_of_logger_factory_category_as_logger()
    {
      const string Source = """
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen67-factory-category").WithHandler((ILogger<ILoggerFactory> logger) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<global::Microsoft.Extensions.Logging.ILoggerFactory>();");
      generatorRun.GeneratorDiagnostics.Count(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_logger_of_logger_factory_category_from_add_logging_factory()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Information)))
          .Map("gen67-factory-category-log").WithHandler((ILogger<ILoggerFactory> logger) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = __loggerFactory.CreateLogger<global::Microsoft.Extensions.Logging.ILoggerFactory>();");

      await Task.CompletedTask;
    }

    public static async Task Should_not_warn_when_telemetry_configures_logging()
    {
      const string Source = """
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .UseTelemetry()
          .Map("gen67-otel").WithHandler((ILogger<Gen67Category> logger) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen67Category;
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = (app.TelemetryLoggerFactory?.CreateLogger<global::Gen67Category>()");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_delegate_typed_http_client()
    {
      const string Source = """
        using System.Net.Http;
        using Microsoft.Extensions.DependencyInjection;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddHttpClient<IGen67Client, Gen67Client>())
          .Map("gen67-http").WithHandler((IGen67Client client) => client.Name).AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        public interface IGen67Client
        {
          string Name { get; }
        }

        public sealed class Gen67Client(HttpClient httpClient) : IGen67Client
        {
          public string Name => httpClient.GetType().Name;
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("client = new global::Gen67Client(");
      generatorRun.GeneratedSource.ShouldNotContain("not registered");

      await Task.CompletedTask;
    }

    public static async Task Should_resolve_typed_clients_in_behavior_and_service_constructors()
    {
      const string Source = """
        using System;
        using System.Net.Http;
        using System.Threading.Tasks;
        using Microsoft.Extensions.DependencyInjection;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services =>
          {
            services.AddHttpClient<IGen67Client, Gen67Client>();
            services.AddSingleton<IGen67Service, Gen67Service>();
          })
          .AddBehavior(typeof(Gen67Behavior))
          .Map("check").WithHandler((IGen67Service service) => service.Name).AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        public interface IGen67Client;
        public sealed class Gen67Client(HttpClient client) : IGen67Client;
        public interface IGen67Service { string Name { get; } }
        public sealed class Gen67Service(IGen67Client client, int retries = 3) : IGen67Service
        {
          public string Name => client.GetType().Name + retries;
        }
        public sealed class Gen67Behavior(IGen67Client client) : INuruBehavior
        {
          public ValueTask HandleAsync(BehaviorContext context, Func<ValueTask> proceed) => proceed();
        }
        """;

      GeneratorRun generatorRun = Run(Source);
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldNotBeEmpty(Describe(generatorRun.GeneratorDiagnostics));
      generatorRun.GeneratedSource.ShouldContain("new global::Gen67Behavior(new global::Gen67Client(");
      generatorRun.GeneratedSource.ShouldContain("new global::Gen67Service(new global::Gen67Client(");
      generatorRun.GeneratedSource.ShouldContain("), 3)");

      GeneratorRun missingGeneratorRun = Run(Source.Replace("services.AddHttpClient<IGen67Client, Gen67Client>();", "", StringComparison.Ordinal));
      foreach (string id in new[] { "NURU050", "NURU051" })
      {
        Diagnostic diagnostic = missingGeneratorRun.GeneratorDiagnostics.Single(diagnostic => diagnostic.Id == id);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("IGen67Client");
      }

      missingGeneratorRun.GeneratedSource.ShouldBeEmpty();

      await Task.CompletedTask;
    }

    public static async Task Should_report_missing_service_constructor_dependencies_by_exact_type()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Microsoft.Extensions.Options;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddSingleton<IGen67Service, Gen67Service>())
          .Map("check").WithHandler((IGen67Service service) => "ok").AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen67Options;
        public interface IGen67Service;
        public sealed class Gen67Service(IOptionsMonitor<Gen67Options> monitor, IOptionsSnapshot<Gen67Options> snapshot,
          IConfigurationSection section, ILoggerProvider provider, IConfigurationRoot root, IOptions<Gen67Options> bound) : IGen67Service;
        """;

      GeneratorRun generatorRun = Run(Source);
      Diagnostic diagnostic = generatorRun.GeneratorDiagnostics.Single(static diagnostic => diagnostic.Id == "NURU051");
      string message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
      message.ShouldContain("IOptionsMonitor<");
      message.ShouldContain("IOptionsSnapshot<");
      message.ShouldContain("IConfigurationSection");
      message.ShouldContain("ILoggerProvider");
      message.ShouldNotContain("IConfigurationRoot");
      message.ShouldNotContain("IOptions<");

      await Task.CompletedTask;
    }

    public static async Task Should_bind_options_for_service_and_behavior_constructors()
    {
      const string Source = """
        using System;
        using System.Threading.Tasks;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Options;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddSingleton<IGen67Service, Gen67Service>())
          .AddBehavior(typeof(Gen67Behavior))
          .Map("check").WithHandler((IGen67Service service) => service.Name).AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        [ConfigurationKey("Api")]
        public sealed class Gen67Options { public string Name { get; set; } = "ok"; }
        [ConfigurationKey("Pipeline")]
        public sealed class Gen67Settings { public string Name { get; set; } = "ok"; }
        public sealed class ApiValidator : IValidateOptions<Gen67Options>
        {
          public ValidateOptionsResult Validate(string? name, Gen67Options options) => ValidateOptionsResult.Success;
        }
        public sealed class PipelineValidator : IValidateOptions<Gen67Settings>
        {
          public ValidateOptionsResult Validate(string? name, Gen67Settings options) => ValidateOptionsResult.Success;
        }
        public interface IGen67Service { string Name { get; } }
        public sealed class Gen67Service(IOptions<Gen67Options> options) : IGen67Service
        {
          public string Name => options.Value.Name;
        }
        public sealed class Gen67Behavior(IOptions<Gen67Settings> options) : INuruBehavior
        {
          public ValueTask HandleAsync(BehaviorContext context, Func<ValueTask> proceed) =>
            options.Value.Name.Length > 0 ? proceed() : ValueTask.CompletedTask;
        }
        """;

      GeneratorRun generatorRun = Run(Source);
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldNotBeEmpty(Describe(generatorRun.GeneratorDiagnostics));
      generatorRun.GeneratedSource.ShouldContain("GetSection(\"Api\")");
      generatorRun.GeneratedSource.ShouldContain("GetSection(\"Pipeline\")");
      generatorRun.GeneratedSource.ShouldContain("new global::ApiValidator()");
      generatorRun.GeneratedSource.ShouldContain("new global::PipelineValidator()");
      generatorRun.GeneratedSource.ShouldContain("new global::Gen67Service(__Resolve__fw_IOptions_");
      generatorRun.GeneratedSource.ShouldContain("new global::Gen67Behavior(__Resolve__fw_IOptions_");

      await Task.CompletedTask;
    }

    public static async Task Should_report_nuru050_for_unbound_options_monitor()
    {
      const string Source = """
        using Microsoft.Extensions.Options;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen67-monitor").WithHandler((IOptionsMonitor<Gen67Options> options) => options.CurrentValue.Name).AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        public sealed class Gen67Options
        {
          public string Name { get; set; } = "";
        }
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU050").ShouldBeTrue(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }

    public static async Task Should_report_nuru050_for_service_named_like_a_logger()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("gen67-audit").WithHandler((IAuditILogger audit) => "ok").AsCommand().Done()
          .Build();
        return await app.RunAsync([]);

        public interface IAuditILogger;
        """;

      GeneratorRun generatorRun = Run(Source);

      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU050").ShouldBeTrue(Describe(generatorRun.GeneratorDiagnostics));

      await Task.CompletedTask;
    }
  }
}
