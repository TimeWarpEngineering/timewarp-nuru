#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Exercise registration extraction across partial declarations, namespaces and ref/lib assemblies.
#endregion

#region Design
// The implementation inserts a decoy overload at the reference method's token.
// Roslyn-hosted tests run standalone to avoid duplicate analyzer types in the CI assembly.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen82RegistrationExtraction
{
  using System.Globalization;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.Emit;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  [TestTag("Task689")]
  public class RegistrationExtractionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RegistrationExtractionTests>();

    private static List<MetadataReference> BuildReferences()
    {
      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
        references.Add(MetadataReference.CreateFromFile(path));

      return references;
    }

    private static GeneratorDriverRunResult RunNuruGenerator(string source, params MetadataReference[] extraReferences)
    {
      return RunNuruGenerator([CSharpSyntaxTree.ParseText(source, path: "app.cs")], extraReferences);
    }

    private static GeneratorDriverRunResult RunNuruGenerator(SyntaxTree[] syntaxTrees, params MetadataReference[] extraReferences)
    {
      List<MetadataReference> references = BuildReferences();
      references.AddRange(extraReferences);

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen82App",
        syntaxTrees: syntaxTrees,
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    private static PortableExecutableReference EmitLibrary(string source, string assemblyName, bool metadataOnly, string directory)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, path: assemblyName + ".cs");
      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: assemblyName,
        syntaxTrees: [syntaxTree],
        references: BuildReferences(),
        options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

      string path = Path.Combine(Directory.CreateDirectory(directory).FullName, assemblyName + ".dll");
      EmitOptions? emitOptions = metadataOnly ? new EmitOptions(metadataOnly: true) : null;
      EmitResult emitResult;
      using (FileStream fileStream = new(path, FileMode.Create, FileAccess.Write))
      {
        emitResult = cSharpCompilation.Emit(fileStream, options: emitOptions);
      }

      emitResult.Success.ShouldBeTrue(
        string.Join("\n", emitResult.Diagnostics.Select(static diagnostic => diagnostic.ToString())));

      return MetadataReference.CreateFromFile(path);
    }

    private const string AppPreamble = """
      using TimeWarp.Mediator;
      using TimeWarp.Nuru;
      using Microsoft.Extensions.DependencyInjection;

      """;

    public static async Task Should_bind_builder_and_run_in_other_partial_declarations()
    {
      const string Setup = AppPreamble + """
        partial class Program
        {
          static NuruAppBuilder builder;
          static NuruApp app;
          static void Setup() => builder = NuruApp.CreateBuilder();
          static async System.Threading.Tasks.Task<int> Main()
          {
            Setup();
            BuildApp();
            return await app.RunAsync([]);
          }
        }
        """;
      const string Build = AppPreamble + """
        partial class Program
        {
          static void BuildApp()
          {
            app = builder.Map("cross-file").WithHandler(static () => "ok").AsQuery().Done().Build();
          }
        }
        """;
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator([
        CSharpSyntaxTree.ParseText(Build, path: "build.cs"),
        CSharpSyntaxTree.ParseText(Setup, path: "setup.cs")]);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "NURU_S999" || diagnostic.Id == "NURU_I001");
      generatorDriverRunResult.Results[0].GeneratedSources.ShouldContain(static generatedSourceResult => generatedSourceResult.SourceText.ToString().Contains("cross-file", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task Should_lower_short_service_names_in_a_namespace()
    {
      const string App = AppPreamble + """
        using Feature;
        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(static services => services.AddFeature())
          .Map("feature").WithHandler(static (IThing thing) => thing.ToString()).AsQuery().Done()
          .Build();
        return await app.RunAsync([]);

        namespace Feature
        {
          public interface IThing { }
          public sealed class Thing : IThing { }
          public static class Extensions
          {
            public static IServiceCollection AddFeature(this IServiceCollection services)
              => services.AddSingleton<IThing, Thing>();
          }
        }
        """;
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(App);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "NURU050" || diagnostic.Id == "NURU052");
      generatorDriverRunResult.Results[0].GeneratedSources.ShouldContain(static generatedSourceResult => generatedSourceResult.SourceText.ToString().Contains("new global::Feature.Thing", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task Should_report_supplied_instances_without_constructing_them()
    {
      const string App = AppPreamble + """
        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(static services =>
          {
            services.AddSingleton(new Settings());
            services.AddSingleton(typeof(ISettings), new Settings());
            services.AddSingleton(typeof(Other));
            services.AddSingleton<Other>(MakeOther);
          })
          .Map("settings").WithHandler(static (ISettings service) => "ok").AsQuery().Done()
          .Build();
        return await app.RunAsync([]);
        public interface ISettings { }
        public sealed class Settings : ISettings { }
        static Other MakeOther(System.IServiceProvider provider) => new Other();
        public sealed class Other { }
        """;
      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(App);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      generatorDriverRunResult.Diagnostics.Count(static diagnostic => diagnostic.Id == "NURU053"
        && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("instance", StringComparison.Ordinal)).ShouldBe(2);
      generatorDriverRunResult.Diagnostics.Count(static diagnostic => diagnostic.Id == "NURU053"
        && diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("factory delegate", StringComparison.Ordinal)).ShouldBe(1);
      generatorDriverRunResult.Results[0].GeneratedSources.ShouldNotContain(static generatedSourceResult => generatedSourceResult.SourceText.ToString().Contains("new global::Settings", StringComparison.Ordinal));
      await Task.CompletedTask;
    }

    public static async Task Should_match_lib_overload_when_reference_tokens_differ()
    {
      const string Library = """
        using Microsoft.Extensions.DependencyInjection;
        public interface IWanted { }
        public sealed class Wanted : IWanted { }
        public sealed class Decoy { }
        public static class Extensions
        {
          public static IServiceCollection AddFeature(this IServiceCollection services)
            => services.AddSingleton<IWanted, Wanted>();
        }
        """;
      const string App = AppPreamble + """
        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(static services => services.AddFeature())
          .Map("wanted").WithHandler(static (IWanted service) => "ok").AsQuery().Done()
          .Build();
        return await app.RunAsync([]);
        """;
      DirectoryInfo rootDirectoryInfo = Directory.CreateTempSubdirectory();
      try
      {
        MetadataReference libraryMetadataReference = EmitLibrary(Library, "SplitLib", true, Path.Combine(rootDirectoryInfo.FullName, "ref", "net10.0"));
        string implementation = Library.Replace("public static IServiceCollection AddFeature", """
          public static IServiceCollection AddFeature(this IServiceCollection services, int value)
            => services.AddSingleton<Decoy>();
          public static IServiceCollection AddFeature
          """, StringComparison.Ordinal);
        EmitLibrary(implementation, "SplitLib", false, Path.Combine(rootDirectoryInfo.FullName, "lib", "net10.0"));
        GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(App, libraryMetadataReference);
        generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
        generatorDriverRunResult.Diagnostics.ShouldNotContain(static diagnostic => diagnostic.Id == "NURU050" || diagnostic.Id == "NURU052");
        string generated = string.Join("\n", generatorDriverRunResult.Results[0].GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));
        generated.ShouldContain("new global::Wanted");
      }
      finally
      {
        rootDirectoryInfo.Delete(recursive: true);
      }

      await Task.CompletedTask;
    }

  }
}
