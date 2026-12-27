#!/usr/bin/env -S dotnet --
#:property PublishAot=false
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp
#:package Microsoft.Extensions.Http

#region Purpose
// Compare every public builder overload against calls bound by Roslyn and walked by the interpreter.
#endregion

#region Design
// Count distinct original definitions by declaring type and name. Repeated calls and constructed
// generic types cannot cover another overload. An endpoint parameter has no known parent,
// so require a receiver diagnostic for its completion call.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.BuilderCoverage
{
  using System.Reflection;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using Microsoft.CodeAnalysis.CSharp.Syntax;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class BuilderCoverageTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<BuilderCoverageTests>();

    private static CSharpCompilation Compile(string source)
    {
      string trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        "BuilderCoverage",
        [CSharpSyntaxTree.ParseText("using System; using TimeWarp.Nuru; using Microsoft.Extensions.DependencyInjection;\n" + source, path: "appModel.cs")],
        trusted.Split(Path.PathSeparator).Select(path => MetadataReference.CreateFromFile(path)),
        new CSharpCompilationOptions(OutputKind.ConsoleApplication));
      cSharpCompilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
      return cSharpCompilation;
    }

    private static ExtractionResult Interpret(SemanticModel semanticModel, Microsoft.CodeAnalysis.SyntaxNode syntaxNode)
    {
      InvocationExpressionSyntax buildInvocationExpressionSyntax = syntaxNode.DescendantNodes().OfType<InvocationExpressionSyntax>()
        .First(invocationExpressionSyntax => invocationExpressionSyntax.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" });
      return new DslInterpreter(semanticModel, CancellationToken.None).InterpretBuildCall(syntaxNode, buildInvocationExpressionSyntax);
    }

    public static async Task Every_public_builder_member_is_interpreted_or_reported()
    {
      CSharpCompilation cSharpCompilation = Compile("""
        const string Text = "status";
        const bool Enabled = 1 + 1 == 2;
        Other.Map().ConfigureServices().Build();
        var builder = NuruApp.CreateBuilder().WithName(Text).WithDescription(Text + " app")
          .AddConfiguration().ConfigureServices(s => s.AddSingleton<object>())
          .UseMicrosoftDependencyInjection().UseTerminal(null!).UseDirectInvoke()
          .UseVerbatimRendererOutput().UseProblemRendererForErrors()
          .UseTelemetry().UseTelemetry(o => o.ServiceName = Text)
          .AddRepl().AddRepl(o => o.AutoStartWhenEmpty = Enabled)
          .ConfigureHelp(o => { o.ShowCompletionRoutes = Enabled; o.ExcludePatterns = [Text + "*"]; })
          .AddTypeConverter(new EnumTypeConverter<DayOfWeek>()).AddBehavior(typeof(object))
          .DiscoverEndpoints().DiscoverEndpoints(typeof(object)).Map<object>()
          .AddCheckUpdatesRoute().AddMcpRoute().AddServeRoute();
        builder.WithGroupPrefix("one").WithGroupPrefix("two")
          .Map("child").WithAlias("kid").WithHandler(() => 1).WithDescription(Text).WithExample(Text)
          .AsCommand().AsQuery().AsIdempotentCommand().LocalOnly().Exclusive().Done().Done().Done();
        builder.Map(Text).WithHandler(() => 2).WithAlias("st").WithDescription(Text)
          .WithExample(description: Text, command: Text + " now").Implements<IFilter>(f => f.Name = "test")
          .AsQuery().AsCommand().AsIdempotentCommand().LocalOnly().Exclusive().Done();
        builder.Map("first").WithHandler(() => 3).Map("second").WithHandler(() => 4).AsQuery().EnableCompletion();
        builder.Map("third").WithHandler(() => 5).AsCommand().Builder.WithName(Text);
        NuruAppBuilder parent = builder.Map("fourth").WithHandler(() => 6);
        parent.Build();

        interface IFilter { string Name { get; set; } }
        class Other
        {
          public static Other Map() => new();
          public Other ConfigureServices() => this;
          public void Build() { }
          public void AppCompletion() => NuruApp.CreateBuilder().EnableCompletion().Map("last").WithHandler(() => 7).Build();
          public void Unsupported(EndpointBuilder<NuruAppBuilder> endpoint) => endpoint.EnableCompletion().Build();
        }
        """);
      SyntaxTree syntaxTree = cSharpCompilation.SyntaxTrees.Single();
      SemanticModel semanticModel = cSharpCompilation.GetSemanticModel(syntaxTree);
      CompilationUnitSyntax compilationUnitSyntax = syntaxTree.GetCompilationUnitRoot();
      InvocationExpressionSyntax[] calls = [.. compilationUnitSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>()];
      InvocationExpressionSyntax buildInvocationExpressionSyntax = calls.Single(invocationExpressionSyntax => invocationExpressionSyntax.ToString() == "parent.Build()");
      ExtractionResult extractionResult = new DslInterpreter(semanticModel, CancellationToken.None).InterpretBuildCall(compilationUnitSyntax, buildInvocationExpressionSyntax);
      extractionResult.Diagnostics.ShouldBeEmpty();
      AppModel appModel = extractionResult.AppModel.ShouldNotBeNull();
      appModel.Name.ShouldBe("status");
      appModel.Description.ShouldBe("status app");
      appModel.HasCompletion.ShouldBeTrue();
      appModel.HasRepl.ShouldBeTrue();
      appModel.AutoStartWhenEmpty.ShouldBeTrue();
      appModel.OptionsHelpModel!.ShowCompletionRoutes.ShouldBeTrue();
      appModel.OptionsHelpModel.ExcludePatternsEquatableArray.Single().ShouldBe("status*");
      appModel.RoutesEquatableArray.Length.ShouldBe(6);
      appModel.RoutesEquatableArray.Single(routeDefinition => routeDefinition.FullPattern == "one two child")
        .AliasesEquatableArray.Single().ShouldBe("kid");
      RouteDefinition statusRouteDefinition = appModel.RoutesEquatableArray.Single(routeDefinition => routeDefinition.OriginalPattern == "status");
      statusRouteDefinition.MessageType.ToString().ShouldBe("IdempotentCommand");
      appModel.RoutesEquatableArray.Single(routeDefinition => routeDefinition.OriginalPattern == "first")
        .MessageType.ToString().ShouldBe("Unspecified");
      appModel.RoutesEquatableArray.Single(routeDefinition => routeDefinition.OriginalPattern == "second")
        .MessageType.ToString().ShouldBe("Query");
      appModel.RoutesEquatableArray.Single(routeDefinition => routeDefinition.OriginalPattern == "third")
        .MessageType.ToString().ShouldBe("Command");
      statusRouteDefinition.ExamplesEquatableArray.Single().Command.ShouldBe("status now");
      MethodDeclarationSyntax FindMethod(string name) => compilationUnitSyntax.DescendantNodes().OfType<MethodDeclarationSyntax>()
        .Single(methodDeclarationSyntax => methodDeclarationSyntax.Identifier.ValueText == name);
      ExtractionResult completionExtractionResult = Interpret(semanticModel, FindMethod("AppCompletion"));
      completionExtractionResult.Diagnostics.ShouldBeEmpty();
      completionExtractionResult.AppModel.ShouldNotBeNull().HasCompletion.ShouldBeTrue();
      Interpret(semanticModel, FindMethod("Unsupported")).Diagnostics.Single().Id.ShouldBe("NURU_S999");

      HashSet<ISymbol> bound = [with(SymbolEqualityComparer.Default)];
      foreach (InvocationExpressionSyntax invocationExpressionSyntax in calls)
      {
        if (semanticModel.GetSymbolInfo(invocationExpressionSyntax).Symbol is IMethodSymbol methodSymbol)
          bound.Add((methodSymbol.ReducedFrom ?? methodSymbol).OriginalDefinition);
      }

      Assembly[] assemblies = [typeof(NuruAppBuilder).Assembly, typeof(McpHost.NuruMcpHostOptions).Assembly, typeof(Daemon.NuruDaemonOptions).Assembly];
      Type[] exported = [.. assemblies.SelectMany(assembly => assembly.GetExportedTypes())];
      HashSet<Type> builders = [.. exported.Where(type => type.IsClass && !type.IsAbstract
        && type.Name.Split('`')[0].EndsWith("Builder", StringComparison.Ordinal)
        && !type.GetInterfaces().Any(interfaceType => interfaceType.IsGenericType && interfaceType.GetGenericTypeDefinition() == typeof(IKeyBindingBuilder<>)))];

      bool IsBuilder(Type type) => builders.Contains(type.IsGenericType ? type.GetGenericTypeDefinition() : type);

      bool IsBuilderExtension(MethodInfo methodInfo)
      {
        if (!methodInfo.IsDefined(typeof(System.Runtime.CompilerServices.ExtensionAttribute)))
          return false;

        Type receiverType = methodInfo.GetParameters()[0].ParameterType;
        return IsBuilder(receiverType) || (receiverType.IsGenericParameter && receiverType.GetGenericParameterConstraints().Any(IsBuilder));
      }

      foreach (Type type in exported.Where(type => builders.Contains(type) || (type.IsAbstract && type.IsSealed)))
      {
        IEnumerable<MethodInfo> methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
        if (!builders.Contains(type))
          methods = methods.Where(IsBuilderExtension);
        INamedTypeSymbol? namedTypeSymbol = cSharpCompilation.GetTypeByMetadataName(type.FullName!);
        foreach (IGrouping<string, MethodInfo> grouping in methods.GroupBy(methodInfo => methodInfo.Name))
        {
          if (grouping.Key is "get_Builder" or "op_Implicit" && type == typeof(EndpointBuilder<>))
            continue;
          if (grouping.Key == "get_Services" && type == typeof(NuruAppBuilder))
          {
            type.GetProperty("Services")!.GetCustomAttribute<ObsoleteAttribute>().ShouldNotBeNull();
            continue;
          }

          bound.Count(symbol => SymbolEqualityComparer.Default.Equals(symbol.ContainingType, namedTypeSymbol) && symbol.Name == grouping.Key)
            .ShouldBe(grouping.Count(), $"{type.Name}.{grouping.Key}");
        }
      }

      await Task.CompletedTask;
    }

    private static readonly string[] ExpectedPatterns = ["admin users", "status", "list", "ops jobs", "ops daily run"];

    public static async Task Implicit_endpoint_conversions_resume_at_the_parent()
    {
      CSharpCompilation cSharpCompilation = Compile("""
        var builder = NuruApp.CreateBuilder();
        GroupBuilder<NuruAppBuilder> group = builder.WithGroupPrefix("admin")
          .Map("users").WithHandler(() => 1).AsQuery();
        group.Done().Map("status").WithHandler(() => 2).AsQuery().Done();
        NuruAppBuilder parent = builder.Map("list").WithHandler(() => 3);
        group = parent.WithGroupPrefix("ops").Map("jobs").WithHandler(() => 4);
        group.WithGroupPrefix("daily").Map("run").WithHandler(() => 5).Done();
        NuruApp app = builder.Build();
        """);
      SyntaxTree syntaxTree = cSharpCompilation.SyntaxTrees.Single();
      ExtractionResult extractionResult = Interpret(cSharpCompilation.GetSemanticModel(syntaxTree), syntaxTree.GetCompilationUnitRoot());
      extractionResult.Diagnostics.ShouldBeEmpty();
      extractionResult.AppModel.ShouldNotBeNull().RoutesEquatableArray
        .Select(routeDefinition => routeDefinition.FullPattern).ToArray()
        .ShouldBe(ExpectedPatterns);
      await Task.CompletedTask;
    }

    public static async Task Should_report_unknown_builder_extensions_in_statements_and_chains()
    {
      foreach (string source in new[] { "builder.AddShared(); builder.Build();", "builder.Map(\"test\").WithHandler(() => 1).Done().AddShared().Build();" })
      {
        CSharpCompilation cSharpCompilation = Compile($$"""
          var builder = NuruApp.CreateBuilder();
          {{source}}
          static class SharedExtensions
          {
            public static NuruAppBuilder AddShared(this NuruAppBuilder builder) => builder;
          }
          """);
        SyntaxTree syntaxTree = cSharpCompilation.SyntaxTrees.Single();
        ExtractionResult extractionResult = Interpret(cSharpCompilation.GetSemanticModel(syntaxTree), await syntaxTree.GetRootAsync());
        Diagnostic diagnostic = extractionResult.Diagnostics.Single();
        diagnostic.Id.ShouldBe("NURU_S999");
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldContain("Unrecognized DSL method: AddShared");
      }
    }

    public static async Task Should_report_unreadable_configuration_at_each_value()
    {
      CSharpCompilation cSharpCompilation = Compile("""
        bool flag = args.Length > 0;
        Type[] groups = [typeof(object)];
        NuruApp.CreateBuilder().DiscoverEndpoints(groups)
          .ConfigureHelp(o => { o.ShowCompletionRoutes = flag; o.ExcludePatterns = [args[0]]; })
          .AddRepl(o => o.AutoStartWhenEmpty = flag).Build();
        """);
      SyntaxTree syntaxTree = cSharpCompilation.SyntaxTrees.Single();
      ExtractionResult extractionResult = Interpret(cSharpCompilation.GetSemanticModel(syntaxTree), await syntaxTree.GetRootAsync());
      extractionResult.Diagnostics.Select(diagnostic => diagnostic.Id).ShouldBe(["NURU_D001", "NURU_D001", "NURU_D001", "NURU_D001"]);
      extractionResult.Diagnostics.Select(diagnostic => syntaxTree.GetText().ToString(diagnostic.Location.SourceSpan)).ShouldBe(["groups", "flag", "args[0]", "flag"]);
      await Task.CompletedTask;
    }

    public static async Task Should_warn_about_named_clients_only_in_generated_di()
    {
      foreach (bool runtime in new[] { false, true })
      {
        CSharpCompilation cSharpCompilation = Compile($$"""
          NuruApp.CreateBuilder().ConfigureServices(s => s.AddHttpClient("named"))
            {{(runtime ? ".UseMicrosoftDependencyInjection()" : "")}}
            .Map("test").WithHandler(() => 1).AsQuery().Done().Build().RunAsync([]);
          """);
        GeneratorDriverRunResult generatorDriverRunResult = CSharpGeneratorDriver.Create(new NuruGenerator()).RunGenerators(cSharpCompilation).GetRunResult();
        generatorDriverRunResult.Results.Single().Exception.ShouldBeNull();
        generatorDriverRunResult.Diagnostics.Count(diagnostic => diagnostic.Id == "NURU052").ShouldBe(runtime ? 0 : 1);
      }

      await Task.CompletedTask;
    }
  }
}
