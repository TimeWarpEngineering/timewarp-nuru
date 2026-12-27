#!/usr/bin/env -S dotnet --
#:property PublishAot=false
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 546: services.AddLogging() with no configure delegate is valid Microsoft.Extensions.Logging
// setup (a factory with no providers). The generator only recognized AddLogging(b => ...), so the
// parameterless call left handlers on a NullLogger and NURU_H007 warned. These tests cover each
// AddLogging call shape: which ones count as logging configured, and that the app compiles.
#endregion

#region Design
// Loading the emitted assembly and inspecting its probe requires a JIT host.
// Roslyn-hosted like generator-67, so the CI multi-mode assembly excludes it (CS0433) and it runs
// standalone. The parameterless test also emits the compiled app, loads it, and runs one command,
// so it checks the logger's runtime type, not just the generated text. The app records the injected
// types in a static probe the test reads by reflection, which keeps console output out of it.
// The analyzers assembly shares parsing types with timewarp-nuru (CS0433); a real app loads it as an analyzer, not as a reference.
// A factory with no providers emits nothing inside the LoggerFactory.Create lambda, and the delegate gets the factory's Logger<T>, not a NullLogger.
// LoggerFactory.Create returns an internal wrapper type, so the test only rules out the null factory.
// A method group may not be reachable from the generated class and an empty factory would drop its providers, so it stays unsupported and NURU_H007 says so.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen68AddLoggingCallShapes
{
  using System.Collections.Immutable;
  using System.Reflection;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class AddLoggingCallShapesTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<AddLoggingCallShapesTests>();

    private static readonly string[] LogCommandArgs = ["gen68-log"];

    private sealed record GeneratorRun(
      ImmutableArray<Diagnostic> GeneratorDiagnostics,
      ImmutableArray<Diagnostic> CompileErrors,
      string GeneratedSource,
      Compilation OutputCompilation);

    private static GeneratorRun Run(string configureServices)
    {
      string source = $$"""
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices({{configureServices}})
          .Map("gen68-log").WithHandler((ILogger<Gen68Category> logger, ILoggerFactory factory) =>
          {
            Gen68Probe.LoggerType = logger.GetType().Name;
            Gen68Probe.FactoryType = factory.GetType().Name;
            return "ok";
          }).AsCommand().Done()
          .Build();
        return await app.RunAsync(args);

        static void ConfigureLogging(ILoggingBuilder builder) => builder.SetMinimumLevel(LogLevel.Warning);

        public sealed class Gen68Category;

        public static class Gen68Probe
        {
          public static string? LoggerType { get; set; }
          public static string? FactoryType { get; set; }
        }
        """;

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
        assemblyName: "Gen68App",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      string generated = string.Join("\n", outputCompilation.SyntaxTrees.Where(eachSyntaxTree => eachSyntaxTree != syntaxTree).Select(static eachSyntaxTree => eachSyntaxTree.ToString()));
      ImmutableArray<Diagnostic> errors = [.. outputCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
      return new GeneratorRun(generatorDiagnostics, errors, generated, outputCompilation);
    }

    private static string Describe(IEnumerable<Diagnostic> diagnostics) =>
      string.Join("\n", diagnostics.Select(static diagnostic => diagnostic.ToString()));

    private static void ShouldConfigureLogging(GeneratorRun generatorRun)
    {
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = __loggerFactory.CreateLogger<global::Gen68Category>();");
      generatorRun.GeneratedSource.ShouldContain("factory = __loggerFactory;");
      generatorRun.GeneratorDiagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBeFalse(Describe(generatorRun.GeneratorDiagnostics));
    }

    private static void ShouldNotConfigureLogging(GeneratorRun generatorRun)
    {
      generatorRun.CompileErrors.ShouldBeEmpty(Describe(generatorRun.CompileErrors));
      generatorRun.GeneratedSource.ShouldContain("logger = global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<global::Gen68Category>();");
      generatorRun.GeneratorDiagnostics.Count(static diagnostic => diagnostic.Id == "NURU_H007").ShouldBe(1, Describe(generatorRun.GeneratorDiagnostics));
    }

    public static async Task Should_give_delegate_a_real_logger_from_parameterless_add_logging()
    {
      GeneratorRun generatorRun = Run("s => s.AddLogging()");

      ShouldConfigureLogging(generatorRun);

      generatorRun.GeneratedSource.ShouldContain("LoggerFactory.Create(builder =>\n    {\n    });");

      using MemoryStream imageMemoryStream = new();
      Microsoft.CodeAnalysis.Emit.EmitResult emitResult = generatorRun.OutputCompilation.Emit(imageMemoryStream);
      emitResult.Success.ShouldBeTrue(Describe(emitResult.Diagnostics));

      Assembly assembly = Assembly.Load(imageMemoryStream.ToArray());
      object? exitCode = assembly.EntryPoint!.Invoke(null, [LogCommandArgs]);
      exitCode.ShouldBe(0);

      Type probeType = assembly.GetType("Gen68Probe")!;
      probeType.GetProperty("LoggerType")!.GetValue(null).ShouldBe("Logger`1");
      probeType.GetProperty("FactoryType")!.GetValue(null).ShouldNotBe("NullLoggerFactory");

      await Task.CompletedTask;
    }

    public static async Task Should_configure_logging_for_parameterless_add_logging_in_block_body()
    {
      ShouldConfigureLogging(Run("services => { services.AddLogging(); }"));

      await Task.CompletedTask;
    }

    public static async Task Should_configure_logging_for_static_extension_call()
    {
      ShouldConfigureLogging(Run("s => LoggingServiceCollectionExtensions.AddLogging(s)"));

      await Task.CompletedTask;
    }

    public static async Task Should_configure_logging_for_static_extension_call_with_lambda()
    {
      GeneratorRun generatorRun = Run("s => LoggingServiceCollectionExtensions.AddLogging(s, b => b.SetMinimumLevel(LogLevel.Warning))");

      ShouldConfigureLogging(generatorRun);
      generatorRun.GeneratedSource.ShouldContain("b.SetMinimumLevel(global::Microsoft.Extensions.Logging.LogLevel.Warning);");

      await Task.CompletedTask;
    }

    public static async Task Should_configure_logging_for_named_configure_argument()
    {
      GeneratorRun generatorRun = Run("s => s.AddLogging(configure: b => b.SetMinimumLevel(LogLevel.Warning))");

      ShouldConfigureLogging(generatorRun);
      generatorRun.GeneratedSource.ShouldContain("b.SetMinimumLevel(global::Microsoft.Extensions.Logging.LogLevel.Warning);");

      await Task.CompletedTask;
    }

    public static async Task Should_configure_logging_for_anonymous_method()
    {
      GeneratorRun generatorRun = Run("s => s.AddLogging(delegate (ILoggingBuilder lb) { lb.SetMinimumLevel(LogLevel.Warning); })");

      ShouldConfigureLogging(generatorRun);
      generatorRun.GeneratedSource.ShouldContain("lb.SetMinimumLevel(global::Microsoft.Extensions.Logging.LogLevel.Warning);");

      await Task.CompletedTask;
    }

    public static async Task Should_warn_for_method_group_configure_delegate()
    {
      ShouldNotConfigureLogging(Run("s => s.AddLogging(ConfigureLogging)"));

      await Task.CompletedTask;
    }

    public static async Task Should_warn_without_add_logging()
    {
      ShouldNotConfigureLogging(Run("s => s.AddSingleton<Gen68Category>()"));

      await Task.CompletedTask;
    }
  }
}
