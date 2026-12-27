#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression for kanban 508-013: [Operation] endpoints declared in a referenced assembly.
// Map<T>() on a referenced type and [assembly: NuruEndpointAssembly(typeof(X))] opt in;
// a referenced assembly adds no route by itself.
#endregion

#region Design
// Roslyn-hosted: the contracts library is a real emitted DLL, so the generator sees only
// metadata symbols (no initializer syntax, no private members). Each case also checks that the
// generated code compiles, which catches an inaccessible type or member in the emitted code.
// One case references the library as a CompilationReference, the IDE project-reference shape,
// where symbols carry syntax from another compilation.
// Omitted members are assigned only when supplied, so the compiled initializer stands.
// [DefaultValue(true)] bool is a value option, not a flag that could only set true.
// Only the mapping app routes ref-add, so its count matches an app that never discovers.
// CS9137 is this harness: it does not enable the interceptors feature.
// One shared reference set lets a CompilationReference library bind to the same framework assemblies as the app instead of being retargeted.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen59ReferencedOperationEndpoints
{
  using System.Collections.Immutable;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.Emit;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class ReferencedOperationEndpointTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ReferencedOperationEndpointTests>();

    private const string Library = """
      using System.ComponentModel;
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Contracts;
      using TimeWarp.Mediator;
      using TimeWarp.Nuru;

      namespace RefContracts;

      [Operation("ref-add", Description = "Add two numbers", Details = "First line.\nSecond line.", Group = "math.basic", Title = "Addition")]
      public sealed class RefAddQuery : IQuery<int>
      {
        [Description("Left operand")]
        public required int X { get; set; }

        public int Y { get; set; } = 5;

        [DefaultValue(3)]
        public int Precision { get; init; } = 3;

        [DefaultValue(true)]
        public bool Round { get; set; } = true;

        public bool Verbose { get; set; }

        public string? Label { get; set; }

        public sealed class Handler : IRequestHandler<RefAddQuery, int>
        {
          public ValueTask<int> Handle(RefAddQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult(query.X + query.Y);
        }
      }

      [Operation("ref-hidden")]
      public sealed class RefHiddenHandlerQuery : IQuery<string>
      {
        internal sealed class Handler : IRequestHandler<RefHiddenHandlerQuery, string>
        {
          public ValueTask<string> Handle(RefHiddenHandlerQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult("hidden");
        }
      }

      [Operation("ref-record")]
      public sealed record RefRecordQuery(string Name, int Count = 7) : IQuery<string>;

      public sealed class RefRecordHandler : IRequestHandler<RefRecordQuery, string>
      {
        public ValueTask<string> Handle(RefRecordQuery query, CancellationToken cancellationToken) =>
          ValueTask.FromResult(query.Name);
      }

      [Operation("ref-note")]
      public sealed record RefNoteQuery(string Title) : IQuery<string>
      {
        public RefNoteQuery() : this("untitled") { }
      }

      public sealed class RefNoteHandler : IRequestHandler<RefNoteQuery, string>
      {
        public ValueTask<string> Handle(RefNoteQuery query, CancellationToken cancellationToken) =>
          ValueTask.FromResult(query.Title);
      }

      [Operation("ref-internal")]
      internal sealed class RefInternalQuery : IQuery<string>
      {
        public sealed class Handler : IRequestHandler<RefInternalQuery, string>
        {
          public ValueTask<string> Handle(RefInternalQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromResult("internal");
        }
      }

      [Operation("ref-not-an-endpoint")]
      public sealed class RefNoKind
      {
      }

      public static class RefMarker
      {
      }
      """;

    private static readonly Lazy<MetadataReference> LibraryReferenceLazy = new(() => EmitLibrary(Library, "RefContractsLib"));

    private static readonly Lazy<MetadataReference> LibraryCompilationReferenceLazy =
      new(() => CompileLibrary(Library, "RefContractsLib").ToMetadataReference());

    public static async Task Should_extract_a_referenced_operation_mapped_with_map_of_t()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;
        using RefContracts;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<RefAddQuery>()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"ref-add\"");
      output.Generated.ShouldContain("global::RefContracts.RefAddQuery");
      output.Generated.ShouldContain("global::RefContracts.RefAddQuery.Handler");
      output.Generated.ShouldContain("Description = \"Add two numbers\"");
      output.Generated.ShouldContain("Details = \"First line.\\nSecond line.\"");
      output.Generated.ShouldContain("GroupPath = [\"math\", \"basic\"]");
      output.Generated.ShouldContain("Title = \"Addition\"");
      output.Generated.ShouldContain("Left operand");
      await Task.CompletedTask;
    }

    public static async Task Should_keep_compiled_initializers_for_referenced_defaults()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;
        using RefContracts;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<RefAddQuery>()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();

      output.Generated.ShouldContain("__command.Y = ");
      output.Generated.ShouldNotContain("Y = 5");
      output.Generated.ShouldContain("Precision = ");
      output.Generated.ShouldContain("__commandDefaults.Precision");

      output.Generated.ShouldContain("\"3\"");
      output.Generated.ShouldNotContain("\"5\"");

      output.Generated.ShouldContain("--Round");
      await Task.CompletedTask;
    }

    public static async Task Should_take_a_referenced_record_parameter_default()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;
        using RefContracts;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<RefRecordQuery>()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"ref-record\"");
      output.Generated.ShouldContain("new(");
      output.Generated.ShouldContain("\"7\"");
      await Task.CompletedTask;
    }

    public static async Task Should_not_emit_an_inaccessible_nested_handler()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;
        using RefContracts;

        NuruApp app = NuruApp.CreateBuilder()
          .Map<RefHiddenHandlerQuery>()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"ref-hidden\"");
      output.Generated.ShouldNotContain("RefHiddenHandlerQuery.Handler");
      output.Diagnostics.Any(static diagnostic => diagnostic.Id == "NURU_H008").ShouldBeTrue();
      await Task.CompletedTask;
    }

    public static async Task Should_require_a_record_parameter_only_on_the_called_constructor()
    {
      Output recordOutput = Generate(MapApp("RefRecordQuery"));

      recordOutput.Errors.ShouldBeEmpty();
      recordOutput.Generated.ShouldContain("ref-record --Name {name} [--Count {count}]");
      recordOutput.Generated.ShouldContain("Missing required value 'Name'");

      foreach (Output noteOutput in new[] { Generate(MapApp("RefNoteQuery")), Generate(MapApp("RefNoteQuery"), LibraryCompilationReferenceLazy.Value) })
      {
        noteOutput.Errors.ShouldBeEmpty();
        noteOutput.Generated.ShouldContain("ref-note [--Title {title}]");
        noteOutput.Generated.ShouldContain("__commandDefaults.Title");
        noteOutput.Generated.ShouldNotContain("Missing required value 'Title'");
      }

      await Task.CompletedTask;
    }

    public static async Task Should_report_at_the_map_call_for_a_compilation_reference()
    {
      Output output = Generate(MapApp("RefHiddenHandlerQuery"), LibraryCompilationReferenceLazy.Value);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"ref-hidden\"");
      Diagnostic h008Diagnostic = output.Diagnostics.Single(static diagnostic => diagnostic.Id == "NURU_H008");
      h008Diagnostic.Location.SourceTree?.FilePath.ShouldBe("app.cs");
      await Task.CompletedTask;
    }

    private static string MapApp(string typeName) => $$"""
      using TimeWarp.Nuru;
      using RefContracts;

      NuruApp app = NuruApp.CreateBuilder()
        .Map<{{typeName}}>()
        .Build();

      return await app.RunAsync(args);
      """;

    public static async Task Should_discover_a_named_assembly_with_discover_endpoints()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;
        using RefContracts;

        [assembly: NuruEndpointAssembly(typeof(RefMarker))]

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"ref-add\"");
      output.Generated.ShouldContain("\"ref-record\"");
      output.Generated.ShouldContain("\"ref-hidden\"");
      output.Generated.ShouldNotContain("ref-internal");
      output.Generated.ShouldNotContain("ref-not-an-endpoint");
      await Task.CompletedTask;
    }

    public static async Task Should_not_discover_a_referenced_assembly_without_opt_in()
    {
      Output output = Generate("""
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Map("local").WithHandler(static () => "local").AsQuery().Done()
          .Build();

        return await app.RunAsync(args);
        """);

      output.Errors.ShouldBeEmpty();
      output.Generated.ShouldContain("\"local\"");
      output.Generated.ShouldNotContain("ref-add");
      output.Generated.ShouldNotContain("RefContracts");
      await Task.CompletedTask;
    }

    public static async Task Should_keep_a_mapped_referenced_endpoint_out_of_discovery()
    {
      Output discoveringOutput = Generate(TwoApps(".DiscoverEndpoints()"));
      Output plainOutput = Generate(TwoApps(""));

      discoveringOutput.Errors.ShouldBeEmpty();
      plainOutput.Errors.ShouldBeEmpty();
      discoveringOutput.Generated.ShouldContain("\"local\"");

      CountOccurrences(discoveringOutput.Generated, "__JsonRouteWords_").ShouldBe(CountOccurrences(plainOutput.Generated, "__JsonRouteWords_"));
      discoveringOutput.Generated.Split('\n').Count(line =>
        line.Contains("__JsonRouteWords_", StringComparison.Ordinal) &&
        line.Contains(" = [\"ref-add\"]", StringComparison.Ordinal)).ShouldBe(1);
      await Task.CompletedTask;
    }

    private static string TwoApps(string discovery) => $$"""
      using System.Threading.Tasks;
      using TimeWarp.Nuru;
      using RefContracts;

      return await Apps.Mapped(args) + await Apps.Other(args);

      public static class Apps
      {
        public static async Task<int> Mapped(string[] args)
        {
          NuruApp app = NuruApp.CreateBuilder()
            .Map<RefAddQuery>()
            .Build();
          return await app.RunAsync(args);
        }

        public static async Task<int> Other(string[] args)
        {
          NuruApp app = NuruApp.CreateBuilder()
            {{discovery}}
            .Map("local").WithHandler(static () => "local").AsQuery().Done()
            .Build();
          return await app.RunAsync(args);
        }
      }
      """;

    private static int CountOccurrences(string text, string value)
    {
      int count = 0;
      int index = text.IndexOf(value, StringComparison.Ordinal);
      while (index >= 0)
      {
        count++;
        index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal);
      }

      return count;
    }

    private sealed record Output(string Generated, ImmutableArray<Diagnostic> Diagnostics, string[] Errors);

    private static Output Generate(string app, MetadataReference? libraryMetadataReference = null)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(app, path: "app.cs");
      List<MetadataReference> references = BuildReferences();
      references.Add(libraryMetadataReference ?? LibraryReferenceLazy.Value);

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "Gen59App",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      GeneratorDriver generatorDriver = CSharpGeneratorDriver.Create(new NuruGenerator())
        .RunGeneratorsAndUpdateCompilation(cSharpCompilation, out Compilation updatedCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);
      GeneratorDriverRunResult generatorDriverRunResult = generatorDriver.GetRunResult();
      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();

      string generated = string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(static generatedSourceResult => generatedSourceResult.SourceText.ToString()));

      string[] errors =
      [
        .. generatorDiagnostics.Concat(updatedCompilation.GetDiagnostics())
          .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && diagnostic.Id != "CS9137")
          .Select(static diagnostic => diagnostic.ToString())
      ];

      return new Output(generated, generatorDiagnostics, errors);
    }

    private static readonly Lazy<ImmutableArray<MetadataReference>> PlatformReferencesLazy = new(static () =>
    {
      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      return
      [
        .. tpa.Split(Path.PathSeparator)
          .Where(static path => path.Length > 0)
          .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
      ];
    });

    private static List<MetadataReference> BuildReferences() => [.. PlatformReferencesLazy.Value];

    private static CSharpCompilation CompileLibrary(string source, string assemblyName)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, path: assemblyName + ".cs");
      return CSharpCompilation.Create(
        assemblyName: assemblyName,
        syntaxTrees: [syntaxTree],
        references: BuildReferences(),
        options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static PortableExecutableReference EmitLibrary(string source, string assemblyName)
    {
      CSharpCompilation cSharpCompilation = CompileLibrary(source, assemblyName);

      using MemoryStream memoryStream = new();
      EmitResult emitResult = cSharpCompilation.Emit(memoryStream);
      emitResult.Success.ShouldBeTrue(
        string.Join("\n", emitResult.Diagnostics.Select(static diagnostic => diagnostic.ToString())));

      memoryStream.Position = 0;
      return MetadataReference.CreateFromStream(memoryStream);
    }
  }
}
