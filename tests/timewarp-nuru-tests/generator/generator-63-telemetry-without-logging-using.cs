#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Kanban 521: a UseTelemetry() app must compile with no Microsoft.Extensions.Logging using in scope.
// The generated logging setup used to call ILoggingBuilder extension methods by instance syntax,
// which only the app's own usings could resolve (CS1061). tests/Directory.Build.props adds a global
// Microsoft.Extensions.Logging using to every test project and hid the bug, so this test compiles
// the app in-memory with Roslyn, where only the usings in the source text below are in scope.
#endregion

#region Design
// The reference list carries the OpenTelemetry and Microsoft.Extensions.Logging assemblies timewarp-nuru references, so only a using is missing, as in a user's app.
// This Roslyn test runs standalone. See tests/ci-tests/Directory.Build.props for the multi-mode CS0433 conflict.
// The reference filter mirrors a consumer build, which loads TimeWarp.Nuru.Analyzers as an analyzer only.
// With no options the endpoint comes from OTEL_EXPORTER_OTLP_ENDPOINT, and tracing, metrics and logging setup are all emitted.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen63TelemetryWithoutLoggingUsing
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  [TestTag("Telemetry")]
  public class TelemetryWithoutLoggingUsingTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<TelemetryWithoutLoggingUsingTests>();

    private static ImmutableArray<Diagnostic> CompileWithGenerator(string source)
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
        assemblyName: "Tel63App",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(
        generators: [new NuruGenerator().AsSourceGenerator()],
        parseOptions: cSharpParseOptions);
      _ = cSharpGeneratorDriver.RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

      generatorDiagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
      outputCompilation.SyntaxTrees.Count().ShouldBeGreaterThan(1);
      return outputCompilation.GetDiagnostics();
    }

    private static string Describe(IEnumerable<Diagnostic> diagnostics) =>
      string.Join("\n", diagnostics.Select(static diagnostic => diagnostic.ToString()));

    public static async Task Should_compile_logging_setup_without_a_logging_using()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .UseTelemetry(options =>
          {
            options.ServiceName = "tel63-cli";
            options.OtlpEndpoint = "http://127.0.0.1:4318";
          })
          .Map("tel63-ping").WithHandler(() => "pong").AsQuery().Done()
          .Build();
        return await app.RunAsync([]);
        """;

      ImmutableArray<Diagnostic> diagnostics = CompileWithGenerator(Source);
      Diagnostic[] errors = [.. diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];

      errors.ShouldBeEmpty(Describe(errors));

      await Task.CompletedTask;
    }

    public static async Task Should_compile_default_telemetry_setup_without_a_logging_using()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .UseTelemetry()
          .Map("tel63-default").WithHandler(() => "ok").AsQuery().Done()
          .Build();
        return await app.RunAsync([]);
        """;

      ImmutableArray<Diagnostic> diagnostics = CompileWithGenerator(Source);
      Diagnostic[] errors = [.. diagnostics.Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];

      errors.ShouldBeEmpty(Describe(errors));

      await Task.CompletedTask;
    }
  }
}
