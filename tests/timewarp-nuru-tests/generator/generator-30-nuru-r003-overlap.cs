#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Regression test for kanban 454-013: unbound boolean flags are route discriminators
// (required to match), so "list --all" + "list {filter?}" must NOT produce a false
// NURU_R003 unreachable-route warning. Bound boolean flags remain optional at match
// time, so a genuine shadow such as "list --verbose" (bound bool) + "list" still
// correctly produces NURU_R003.
//
// The test hosts NuruGenerator in a CSharpGeneratorDriver over in-memory source and
// inspects GeneratorDriverRunResult.Diagnostics for the NURU_R003 diagnostic id.
// A RunAsync call is required so AppExtractor builds an AppModel and runs validation.
//
// Kanban 482-007: optional parameters render as {name?} / {name:type?} in diagnostic
// text (not [name]), and overlap/duplicate diagnostics on optional routes anchor at the
// Map(...) string instead of Location.None.
#endregion

#region Design
// An unbound boolean flag discriminator (list --all vs list {filter?}) gives different required signatures, so NURU_R003 must not fire.
// A bound boolean flag stays optional at match time, so list --verbose (bool) and list reduce to the same signature and NURU_R003 must fire.
// Diagnostics anchor on the source route string and render optional parameters in PatternParser form ({tag?}, {tag:int?}), never the rejected [name] form.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen30NuruR003Overlap
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using System.Linq;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class NuruR003OverlapTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<NuruR003OverlapTests>();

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
        assemblyName: "NuruR003OverlapRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    public static async Task Should_not_emit_nuru_r003_for_unbound_flag_discriminator()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("list --all").WithHandler(() => "all-items").AsQuery().Done()
          .Map("list {filter?}").WithHandler((string? filter) => $"filtered:{filter ?? "none"}").AsQuery().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      bool hasR003 = generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_R003")
        || generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).Any(diagnostic => diagnostic.Id == "NURU_R003");
      hasR003.ShouldBeFalse();

      await Task.CompletedTask;
    }

    public static async Task Should_still_emit_nuru_r003_for_genuine_shadow()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("list --verbose").WithHandler((bool verbose) => verbose ? "verbose-on" : "verbose-off").AsQuery().Done()
          .Map("list").WithHandler(() => "plain").AsQuery().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);

      bool hasR003 = generatorDriverRunResult.Diagnostics.Any(diagnostic => diagnostic.Id == "NURU_R003")
        || generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics).Any(diagnostic => diagnostic.Id == "NURU_R003");
      hasR003.ShouldBeTrue();

      await Task.CompletedTask;
    }

    private static List<Diagnostic> DiagnosticsWithId(GeneratorDriverRunResult generatorDriverRunResult, string id) =>
      [.. generatorDriverRunResult.Diagnostics.Concat(generatorDriverRunResult.Results.SelectMany(generatorRunResult => generatorRunResult.Diagnostics)).Where(diagnostic => diagnostic.Id == id).Distinct()];

    public static async Task Should_allow_partial_overlap_when_a_distinct_input_can_select_each_route()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("deploy {env?}").WithHandler((string? env) => "env").AsCommand().Done()
          .Map("deploy --tag? {tag}").WithHandler((string? tag) => "tag").AsCommand().Done()
          .Map("send --verbose").WithHandler((bool verbose) => "flag").AsCommand().Done()
          .Map("send {file?}").WithHandler((string? file) => "file").AsCommand().Done()
          .Map("copy {file?}").WithHandler((string? file) => "file").AsCommand().Done()
          .Map("copy {*files}").WithHandler((string[] files) => "files").AsCommand().Done()
          .Map("check").WithHandler(() => "one").AsCommand().Done()
          .Map("check").WithHandler(() => "two").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R002").Count.ShouldBe(1);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R003").Count.ShouldBe(0);
      await Task.CompletedTask;
    }

    public static async Task Should_report_shadows_when_scalar_conversion_fails_after_matching()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("get {id:int} --verbose").WithHandler((int id, bool verbose) => "number").AsQuery().Done()
          .Map("get {name}").WithHandler((string name) => "text").AsQuery().Done()
          .Map("set --count {n:int} --verbose").WithHandler((int n, bool verbose) => "number").AsCommand().Done()
          .Map("set --count {value}").WithHandler((string value) => "text").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      List<Diagnostic> shadows = DiagnosticsWithId(generatorDriverRunResult, "NURU_R003");
      shadows.Count.ShouldBe(2);
      string messages = string.Join("\n", shadows.Select(diagnostic => diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)));
      messages.ShouldContain("get {name}");
      messages.ShouldContain("set --count");
      await Task.CompletedTask;
    }

    public static async Task Should_report_only_the_empty_route_shadowed_by_a_bare_raw_catch_all()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("{**args}").WithHandler((string[] args) => "raw").AsCommand().Done()
          .Map("").WithHandler(() => "empty").AsCommand().Done()
          .Map("tail {file}").WithHandler((string file) => "file").AsCommand().Done()
          .Map("tail {**args}").WithHandler((string[] args) => "rest").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R003").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("{**args}");
      await Task.CompletedTask;
    }

    public static async Task Should_compare_each_long_only_option_with_its_counterpart()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("run --count {n:int} --name {s}").WithHandler((int n, string s) => "one").AsCommand().Done()
          .Map("run --count {k:int} --name {t}").WithHandler((int k, string t) => "two").AsCommand().Done()
          .Map("set --count {n:int} --size {s:int}").WithHandler((int n, int s) => "one").AsCommand().Done()
          .Map("set --count {n:int} --size {s:long}").WithHandler((int n, long s) => "two").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R001").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("set --count");
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R003").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("run --count");
      await Task.CompletedTask;
    }

    public static async Task Should_rank_a_short_alias_by_its_own_specificity()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("remote list all").WithAlias("rl").WithHandler(() => "all").AsQuery().Done()
          .Map("rl {filter?}").WithHandler((string? filter) => "filtered").AsQuery().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R003").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("Route 'rl' is unreachable. Route 'rl {filter?}'");
      await Task.CompletedTask;
    }

    public static async Task Should_check_aliases_against_canonical_routes_and_other_aliases()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("admin list users").WithAlias("ls all").WithHandler(() => "list").AsQuery().Done()
          .Map("ls all").WithHandler(() => "other").AsQuery().Done()
          .Map("lookup {id:int}").WithAlias("get").WithHandler((int id) => "one").AsQuery().Done()
          .Map("find {name}").WithAlias("get").WithHandler((string name) => "two").AsQuery().Done()
          .Map("show items {filter?}").WithAlias("view").WithHandler((string? filter) => "items").AsQuery().Done()
          .Map("view").WithHandler(() => "none").AsQuery().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      Diagnostic duplicateDiagnostic = DiagnosticsWithId(generatorDriverRunResult, "NURU_R002").Single();
      duplicateDiagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("ls all");
      (await duplicateDiagnostic.Location.SourceTree!.GetTextAsync()).ToString(duplicateDiagnostic.Location.SourceSpan)
        .ShouldContain("admin list users");
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R001").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("get {id:int}");
      DiagnosticsWithId(generatorDriverRunResult, "NURU_R003").Single().GetMessage(System.Globalization.CultureInfo.InvariantCulture)
        .ShouldContain("view {filter?}");
    }

    public static async Task Should_anchor_nuru_r002_at_optional_route_string_with_parseable_pattern()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => "first").AsCommand().Done()
          .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => "second").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      List<Diagnostic> r002 = DiagnosticsWithId(generatorDriverRunResult, "NURU_R002");

      r002.Count.ShouldBeGreaterThan(0);
      Diagnostic diagnostic = r002[0];
      diagnostic.Location.IsInSource.ShouldBeTrue();
      (await diagnostic.Location.SourceTree!.GetTextAsync()).ToString(diagnostic.Location.SourceSpan)
        .ShouldContain("deploy {env} {tag?}");

      string message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
      message.ShouldContain("deploy {env} {tag?}");
      message.ShouldNotContain("[tag]");

      await Task.CompletedTask;
    }

    public static async Task Should_anchor_nuru_r001_overlap_on_optional_tag()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder([])
          .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => "text").AsCommand().Done()
          .Map("deploy {env} {tag:int?}").WithHandler((string env, int? tag) => "number").AsCommand().Done()
          .Build();

        app.RunAsync([]);
        """;

      GeneratorDriverRunResult generatorDriverRunResult = RunNuruGenerator(Source);
      List<Diagnostic> overlap = [.. DiagnosticsWithId(generatorDriverRunResult, "NURU_R001"), .. DiagnosticsWithId(generatorDriverRunResult, "NURU_R003")];

      overlap.Count.ShouldBeGreaterThan(0);
      foreach (Diagnostic diagnostic in overlap)
      {
        diagnostic.Location.IsInSource.ShouldBeTrue();
        (await diagnostic.Location.SourceTree!.GetTextAsync()).ToString(diagnostic.Location.SourceSpan)
          .ShouldContain("deploy {env} {tag");

        string message = diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
        message.ShouldNotContain("[tag");
        (message.Contains("{tag?}", StringComparison.Ordinal) || message.Contains("{tag:int?}", StringComparison.Ordinal))
          .ShouldBeTrue();
      }

      await Task.CompletedTask;
    }

    public static async Task Should_render_optional_parameter_pattern_syntax_in_parser_form()
    {
      ParameterDefinition untypedParameterDefinition = new(0, "tag", null, null, IsOptional: true, IsCatchAll: false, null);
      ParameterDefinition typedSuffixParameterDefinition = new(0, "tag", "int?", null, IsOptional: true, IsCatchAll: false, null);
      ParameterDefinition typedPrefixParameterDefinition = new(0, "tag", "int", null, IsOptional: true, IsCatchAll: false, null);

      untypedParameterDefinition.PatternSyntax.ShouldBe("{tag?}");
      typedSuffixParameterDefinition.PatternSyntax.ShouldBe("{tag:int?}");
      typedPrefixParameterDefinition.PatternSyntax.ShouldBe("{tag:int?}");

      await Task.CompletedTask;
    }
  }
}
