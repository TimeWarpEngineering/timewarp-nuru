#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-build/timewarp-nuru-build.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp
#:package Microsoft.Build.Utilities.Core
#:package TimeWarp.Amuru.Tools

#region Purpose
// Regression for kanban 508-013: the JSON context MSBuild task registers JSON types of
// [Operation] endpoints that live in a referenced assembly, with the generator's opt-in rules.
#endregion

#region Design
// The task parses only source files, so it reaches a referenced endpoint through the same
// opt-ins the generator honors: [assembly: NuruEndpointAssembly(typeof(X))] and Map<T>().
// The library is a real DLL on disk because the task loads references by path.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen60JsonContextReferencedEndpoints
{
  using System.Collections;
  using Microsoft.Build.Framework;
  using TaskItem = Microsoft.Build.Utilities.TaskItem;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.Emit;
  using TimeWarp.Amuru;
  using TimeWarp.Nuru.Build;

  [TestTag("generator")]
  public class JsonContextReferencedEndpointTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<JsonContextReferencedEndpointTests>();

    private const string Library = """
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Contracts;
      using TimeWarp.Mediator;

      namespace RefJson;

      public sealed class RefJsonResult
      {
        public int Total { get; set; }
      }

      public sealed class RefJsonPayload
      {
        public string Label { get; set; } = "";
      }

      [Operation("ref-json")]
      public sealed class RefJsonQuery : IQuery<RefJsonResult>
      {
        public RefJsonPayload? Payload { get; set; }

        public sealed class Handler : IRequestHandler<RefJsonQuery, RefJsonResult>
        {
          public ValueTask<RefJsonResult> Handle(RefJsonQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new RefJsonResult());
        }
      }

      public static class RefJsonMarker
      {
      }
      """;

    private static readonly Lazy<string> LibraryPathLazy = new(() => EmitLibrary(Library, "RefJsonLib"));

    public static async Task Should_register_json_types_of_a_named_assembly()
    {
      string context = RunTask("""
        using TimeWarp.Nuru;
        using RefJson;

        [assembly: NuruEndpointAssembly(typeof(RefJsonMarker))]

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """);

      context.ShouldContain("typeof(global::RefJson.RefJsonResult)");
      context.ShouldContain("typeof(global::RefJson.RefJsonPayload)");
      await Task.CompletedTask;
    }

    public static async Task Should_register_json_types_of_a_mapped_referenced_endpoint()
    {
      string context = RunTask("""
        using TimeWarp.Nuru;
        using RefJson;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<RefJsonQuery>()
          .Build();

        return await app.RunAsync(args);
        """);

      context.ShouldContain("typeof(global::RefJson.RefJsonResult)");
      context.ShouldContain("typeof(global::RefJson.RefJsonPayload)");
      await Task.CompletedTask;
    }

    public static async Task Should_skip_a_referenced_assembly_without_opt_in()
    {
      string context = RunTask("""
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """);

      context.ShouldNotContain("RefJson");
      await Task.CompletedTask;
    }

    public static async Task Should_register_conditional_expression_body_and_preserve_unchanged_output()
    {
      string context = RunTask("""
        using TimeWarp.Nuru;
        using RefJson;
        class Factory
        {
        #if ROUTES
          public static NuruApp Create() => NuruApp.CreateBuilder()
            .Map("item").WithHandler(() => new RefJsonResult()).AsQuery().Done().Build();
        #endif
        }
        """, "OTHER;ROUTES");

      context.ShouldContain("typeof(global::RefJson.RefJsonResult)");
      await Task.CompletedTask;
    }

    public static async Task Should_diagnose_only_the_unregistered_result()
    {
      const string Source = """
        using TimeWarp.Nuru;
        NuruApp app = NuruApp.CreateBuilder()
          .Map("first").WithHandler(() => new First()).AsQuery().Done()
          .Map("second").WithHandler(() => new Second()).AsQuery().Done().Build();
        return await app.RunAsync(args);
        public record First;
        public record Second;
        namespace TimeWarp.Nuru.Generated
        {
          [System.Text.Json.Serialization.JsonSerializable(typeof(First))]
          internal partial class NuruUserTypesJsonContext;
        }
        """;
      CSharpParseOptions cSharpParseOptions = CSharpParseOptions.Default
        .WithFeatures([new KeyValuePair<string, string>("InterceptorsNamespaces", "TimeWarp.Nuru.Generated")]);
      CSharpCompilation cSharpCompilation = CSharpCompilation.Create("PartialContext",
        [CSharpSyntaxTree.ParseText(Source, cSharpParseOptions, path: "app.cs")],
        ReferencePaths().Select(static path => MetadataReference.CreateFromFile(path)));
      GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(
        generators: [new TimeWarp.Nuru.Generators.NuruGenerator().AsSourceGenerator()], parseOptions: cSharpParseOptions);
      Diagnostic diagnostic = generatorDriver.RunGenerators(cSharpCompilation).GetRunResult().Diagnostics.Single(eachDiagnostic => eachDiagnostic.Id == "NURU_H010");
      diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("Second");
      CSharpParseOptions designTimeCSharpParseOptions = cSharpParseOptions.WithPreprocessorSymbols("NURU_DESIGN_TIME_BUILD");
      CSharpCompilation designTimeCSharpCompilation = cSharpCompilation.RemoveAllSyntaxTrees()
        .AddSyntaxTrees(CSharpSyntaxTree.ParseText(Source, designTimeCSharpParseOptions, path: "app.cs"));
      generatorDriver.WithUpdatedParseOptions(designTimeCSharpParseOptions).RunGenerators(designTimeCSharpCompilation).GetRunResult().Diagnostics
        .Any(eachDiagnostic => eachDiagnostic.Id == "NURU_H010").ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task Should_include_existing_context_without_generating_during_design_time()
    {
      string targets = GetTargetsPath();
      DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory("gen60-");
      try
      {
        string project = Path.Combine(directoryInfo.FullName, "DesignTime.proj");
        await File.WriteAllTextAsync(project, $"""
          <Project>
            <PropertyGroup>
              <DesignTimeBuild>true</DesignTimeBuild>
              <IntermediateOutputPath>obj/</IntermediateOutputPath>
            </PropertyGroup>
            <ItemGroup><Compile Include="app.cs" /></ItemGroup>
            <Import Project="{System.Security.SecurityElement.Escape(targets)}" />
            <Target Name="CoreCompile">
              <Error Condition="'@(Compile)' != 'app.cs;obj/NuruUserTypesJsonContext.g.cs'" Text="Unexpected Compile items: @(Compile)" />
              <Error Condition="!$(DefineConstants.Contains('NURU_DESIGN_TIME_BUILD'))" Text="Missing generator design-time symbol" />
            </Target>
          </Project>
          """);
        string output = directoryInfo.CreateSubdirectory("obj").FullName;
        await File.WriteAllTextAsync(Path.Combine(output, "NuruUserTypesJsonContext.g.cs"), "");
        int exitCode = await DotNet.MsBuild()
          .WithProject(project)
          .WithTarget("CoreCompile")
          .RunAsync();
        exitCode.ShouldBe(0);
        Directory.GetFiles(output).Length.ShouldBe(1);
      }
      finally
      {
        directoryInfo.Delete(recursive: true);
      }
    }

    public static async Task Should_skip_compilation_after_an_intervening_design_time_build()
    {
      DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory("gen60-");
      try
      {
        string project = Path.Combine(directoryInfo.FullName, "Incremental.csproj");
        string taskDirectory = AppContext.BaseDirectory;
        await File.WriteAllTextAsync(project, $"""
          <Project Sdk="Microsoft.NET.Sdk">
            <PropertyGroup>
              <TargetFramework>net11.0</TargetFramework>
              <_NuruBuildTaskDir>{System.Security.SecurityElement.Escape(taskDirectory)}/</_NuruBuildTaskDir>
            </PropertyGroup>
            <Import Project="{System.Security.SecurityElement.Escape(GetTargetsPath())}" />
          </Project>
          """);
        await File.WriteAllTextAsync(Path.Combine(directoryInfo.FullName, "Item.cs"), "public record Item;");
        (await DotNet.MsBuild().WithProject(project).WithRestore().WithTarget("Build").RunAsync()).ShouldBe(0);
        string assembly = Directory.GetFiles(Path.Combine(directoryInfo.FullName, "obj"), "Incremental.dll", SearchOption.AllDirectories)
          .Single(path => Path.GetFileName(Path.GetDirectoryName(path)) == "net11.0");
        DateTime compiled = File.GetLastWriteTimeUtc(assembly);

        (await DotNet.MsBuild().WithProject(project).WithTarget("Compile")
          .WithProperty("DesignTimeBuild", "true")
          .WithProperty("SkipCompilerExecution", "true")
          .WithProperty("ProvideCommandLineArgs", "true")
          .RunAsync()).ShouldBe(0);
        (await DotNet.MsBuild().WithProject(project).WithTarget("Build").RunAsync()).ShouldBe(0);
        File.GetLastWriteTimeUtc(assembly).ShouldBe(compiled);
      }
      finally
      {
        directoryInfo.Delete(recursive: true);
      }
    }

    private static string GetTargetsPath([CallerFilePath] string thisFile = "") =>
      Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "..",
        "source", "timewarp-nuru-build", "build", "TimeWarp.Nuru.Build.targets"));

    private static string RunTask(string source, string constants = "")
    {
      string directory = Path.Combine(Path.GetTempPath(), $"gen60-{Guid.NewGuid():N}");
      Directory.CreateDirectory(directory);
      string sourcePath = Path.Combine(directory, "app.cs");
      File.WriteAllText(sourcePath, source);

      List<ITaskItem> references = [.. ReferencePaths().Select(static path => new TaskItem(path))];
      references.Add(new TaskItem(LibraryPathLazy.Value));

      RecordingBuildEngine recordingBuildEngine = new();
      GenerateNuruJsonContextTask generateNuruJsonContextTask = new()
      {
        BuildEngine = recordingBuildEngine,
        SourceFiles = [new TaskItem(sourcePath)],
        References = [.. references],
        DefineConstants = constants,
        LangVersion = "preview",
        IntermediateOutputPath = directory
      };

      generateNuruJsonContextTask.Execute().ShouldBeTrue(string.Join("\n", recordingBuildEngine.Errors));
      if (generateNuruJsonContextTask.GeneratedFiles.Length == 0)
        return "";

      string output = generateNuruJsonContextTask.GeneratedFiles[0].ItemSpec;
      if (constants.Length > 0)
      {
        File.SetLastWriteTimeUtc(output, DateTime.UnixEpoch);
        generateNuruJsonContextTask.Execute().ShouldBeTrue();
        File.GetLastWriteTimeUtc(output).ShouldBe(DateTime.UnixEpoch);
        string content = File.ReadAllText(output);
        generateNuruJsonContextTask.DefineConstants = "";
        generateNuruJsonContextTask.Execute().ShouldBeTrue();
        File.Exists(output).ShouldBeFalse();
        return content;
      }

      return File.ReadAllText(output);
    }

    private static IEnumerable<string> ReferencePaths()
    {
      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      return tpa.Split(Path.PathSeparator).Where(static path => path.Length > 0);
    }

    private static string EmitLibrary(string source, string assemblyName)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, path: assemblyName + ".cs");
      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: assemblyName,
        syntaxTrees: [syntaxTree],
        references: [.. ReferencePaths().Select(static path => MetadataReference.CreateFromFile(path))],
        options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

      string path = Path.Combine(Path.GetTempPath(), $"{assemblyName}-{Guid.NewGuid():N}.dll");
      EmitResult emitResult;
      using (FileStream fileStream = new(path, FileMode.Create, FileAccess.Write))
      {
        emitResult = cSharpCompilation.Emit(fileStream);
      }

      emitResult.Success.ShouldBeTrue(
        string.Join("\n", emitResult.Diagnostics.Select(static diagnostic => diagnostic.ToString())));
      return path;
    }

    private sealed class RecordingBuildEngine : IBuildEngine
    {
      public List<string> Errors { get; } = [];

      public bool ContinueOnError => false;

      public int LineNumberOfTaskNode => 0;

      public int ColumnNumberOfTaskNode => 0;

      public string ProjectFileOfTaskNode => "gen60.csproj";

      public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties, IDictionary targetOutputs) => false;

      public void LogCustomEvent(CustomBuildEventArgs e) { }

      public void LogErrorEvent(BuildErrorEventArgs e) => Errors.Add(e.Message ?? "");

      public void LogMessageEvent(BuildMessageEventArgs e) { }

      public void LogWarningEvent(BuildWarningEventArgs e) { }
    }
  }
}
