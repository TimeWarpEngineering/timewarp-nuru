#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:project $(SourceDirectory)timewarp-nuru-analyzers/timewarp-nuru-analyzers.csproj
#:package Microsoft.CodeAnalysis.CSharp

#region Purpose
// Task 321: full configuration sources are emitted only for AddConfiguration(),
// a constructor parameter of type IConfiguration, IConfigurationRoot, or IOptions<T>,
// or such a parameter on a handler.
// Task 501: otherwise a blank root is built only when generated code reads it or a container
// (generated mediator, runtime DI) can hand IConfiguration out. A plain app builds none.
#endregion

#region Design
// When nothing reads configuration no root is built and services get null.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen52ConfigurationDetection
{
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.CSharp;
  using TimeWarp.Nuru.Generators;

  [TestTag("generator")]
  public class ConfigurationDetectionTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<ConfigurationDetectionTests>();

    private const string FullMarker = "CONFIGURATION (from AddConfiguration())";
    private const string MinimalMarker = "Minimal configuration for service initialization";

    private static GeneratorDriverRunResult RunNuruGenerator(string source, string? library = null)
    {
      SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source);

      string tpa = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
      List<MetadataReference> references = [];
      foreach (string path in tpa.Split(Path.PathSeparator))
      {
        references.Add(MetadataReference.CreateFromFile(path));
      }

      if (library is not null)
      {
        CSharpCompilation libraryCSharpCompilation = CSharpCompilation.Create(
          "ExternalServices", [CSharpSyntaxTree.ParseText(library)], references,
          new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using MemoryStream memoryStream = new();
        libraryCSharpCompilation.Emit(memoryStream).Success.ShouldBeTrue();
        references.Add(MetadataReference.CreateFromImage(memoryStream.ToArray()));
      }

      CSharpCompilation cSharpCompilation = CSharpCompilation.Create(
        assemblyName: "ConfigurationDetectionRepro",
        syntaxTrees: [syntaxTree],
        references: references,
        options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

      CSharpGeneratorDriver cSharpGeneratorDriver = CSharpGeneratorDriver.Create(new NuruGenerator());
      GeneratorDriver ranGeneratorDriver = cSharpGeneratorDriver.RunGenerators(cSharpCompilation);
      return ranGeneratorDriver.GetRunResult();
    }

    private static string GeneratedSource(GeneratorDriverRunResult generatorDriverRunResult)
    {
      generatorDriverRunResult.Results.Length.ShouldBe(1);
      generatorDriverRunResult.Results[0].Exception.ShouldBeNull();
      return string.Join(
        "\n",
        generatorDriverRunResult.Results[0].GeneratedSources.Select(generatedSourceResult => generatedSourceResult.SourceText.ToString()));
    }

    private static void ShouldEmitFull(string source, string? library = null)
    {
      string generatedSource = GeneratedSource(RunNuruGenerator(source, library));
      generatedSource.ShouldContain(FullMarker);
      generatedSource.ShouldContain("__configArgList");
      generatedSource.ShouldNotContain(MinimalMarker);
    }

    private static void ShouldEmitNone(string source)
    {
      string generatedSource = GeneratedSource(RunNuruGenerator(source));
      generatedSource.ShouldNotContain(FullMarker);
      generatedSource.ShouldNotContain(MinimalMarker);
      generatedSource.ShouldNotContain("ConfigurationBuilder()");
      generatedSource.ShouldNotContain("__configArgList");
      generatedSource.ShouldContain("EnsureServicesInitialized(app, null);");
    }

    public static async Task NoConfigurationUsage_Should_EmitNoConfiguration()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("ping")
            .WithHandler(() => "pong")
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitNone(Source);
      await Task.CompletedTask;
    }

    public static async Task AddConfigurationCall_Should_EmitFullConfiguration()
    {
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .AddConfiguration()
          .Map("ping")
            .WithHandler(() => "pong")
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitFull(Source);
      await Task.CompletedTask;
    }

    private static string ShowApp(string handler) => $$"""
      using Microsoft.Extensions.Configuration;
      using TimeWarp.Nuru;

      NuruApp app = NuruApp.CreateBuilder()
        .Map("show")
          .WithHandler({{handler}})
          .AsQuery()
          .Done()
        .Build();

      return await app.RunAsync(args);
      """;

    public static async Task LambdaIConfiguration_Should_EmitFullConfiguration()
    {
      ShouldEmitFull(ShowApp("""(IConfiguration configuration) => configuration["k"] ?? string.Empty"""));
      await Task.CompletedTask;
    }

    public static async Task NullableIConfiguration_Should_EmitFullConfiguration()
    {
      ShouldEmitFull(ShowApp("""(IConfiguration? configuration) => configuration?["k"] ?? string.Empty"""));
      await Task.CompletedTask;
    }

    public static async Task QualifiedIConfiguration_Should_EmitFullConfiguration()
    {
      ShouldEmitFull(ShowApp("""(Microsoft.Extensions.Configuration.IConfiguration configuration) => configuration["k"] ?? string.Empty"""));
      await Task.CompletedTask;
    }

    public static async Task LambdaIConfigurationRoot_Should_EmitFullConfiguration()
    {
      ShouldEmitFull(ShowApp("""(IConfigurationRoot root) => root["k"] ?? string.Empty"""));
      await Task.CompletedTask;
    }

    public static async Task LambdaIOptions_Should_EmitFullConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Options;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("show")
            .WithHandler((IOptions<DatabaseOptions> options) => options.Value.Host)
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);

        public class DatabaseOptions
        {
          public string Host { get; set; } = "";
        }
        """;

      ShouldEmitFull(Source);
      await Task.CompletedTask;
    }

    public static async Task LambdaIOptionsSnapshot_Should_EmitNoConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Options;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddSingleton<IOptionsSnapshot<DatabaseOptions>, DatabaseSnapshot>())
          .Map("show")
            .WithHandler((IOptionsSnapshot<DatabaseOptions> options) => options.Value.Host)
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);

        public sealed class DatabaseSnapshot : IOptionsSnapshot<DatabaseOptions>
        {
          public DatabaseOptions Value { get; } = new();
          public DatabaseOptions Get(string? name) => Value;
        }

        public class DatabaseOptions
        {
          public string Host { get; set; } = "";
        }
        """;

      ShouldEmitNone(Source);
      await Task.CompletedTask;
    }

    public static async Task MethodGroupIConfiguration_Should_EmitFullConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("show")
            .WithHandler(Handlers.Show)
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);

        internal static class Handlers
        {
          internal static string Show(IConfiguration configuration) => configuration["k"] ?? "";
        }
        """;

      ShouldEmitFull(Source);
      await Task.CompletedTask;
    }

    public static async Task UnrelatedIConfigurationHelper_Should_EmitNoConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Nuru;

        static string Read(IConfiguration configuration) => configuration["k"] ?? "";

        NuruApp app = NuruApp.CreateBuilder()
          .Map("ping")
            .WithHandler(() => "pong")
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitNone(Source);
      await Task.CompletedTask;
    }

    public static async Task AnonymousMethodIConfiguration_Should_EmitFullConfiguration()
    {
      ShouldEmitFull(ShowApp("""delegate (IConfiguration configuration) { return configuration["k"] ?? ""; }"""));
      await Task.CompletedTask;
    }

    public static async Task EndpointConstructorIConfiguration_Should_EmitFullConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("show")]
        public sealed class ShowQuery : IQuery<Unit>
        {
          public sealed class Handler(IConfiguration configuration) : IRequestHandler<ShowQuery, Unit>
          {
            public ValueTask<Unit> Handle(ShowQuery query, CancellationToken cancellationToken)
            {
              _ = configuration;
              _ = query;
              _ = cancellationToken;
              return Unit.ValueTask;
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitFull(Source);
      await Task.CompletedTask;
    }

    public static async Task EndpointConstructorIOptions_Should_EmitFullConfiguration()
    {
      const string Imports = """
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Options;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        """;
      const string Endpoint = """
        public class DatabaseOptions
        {
          public string Host { get; set; } = "";
        }

        [NuruRoute("show")]
        public sealed class ShowQuery : IQuery<Unit>
        {
          public sealed class Handler(IOptions<DatabaseOptions> options) : IRequestHandler<ShowQuery, Unit>
          {
            public ValueTask<Unit> Handle(ShowQuery query, CancellationToken cancellationToken)
            {
              _ = options;
              _ = query;
              _ = cancellationToken;
              return Unit.ValueTask;
            }
          }
        }
        """;
      const string App = """
        NuruApp app = NuruApp.CreateBuilder()
          .UseDirectInvoke()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitFull(Imports + "\n" + App + "\n" + Endpoint);
      const string Source = "using TimeWarp.Nuru;\n[assembly: NuruEndpointAssembly(typeof(ShowQuery))]\n" + App;
      ShouldEmitFull(Source, Imports + "\n" + Endpoint);
      await Task.CompletedTask;
    }

    public static async Task ReferencedBehaviorIConfiguration_Should_EmitFullConfiguration()
    {
      const string Library = """
        using System;
        using System.Threading.Tasks;
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Nuru;

        public sealed class ConfigBehavior(IConfiguration configuration) : INuruBehavior
        {
          public ValueTask HandleAsync(BehaviorContext context, Func<ValueTask> proceed)
          {
            _ = configuration;
            return proceed();
          }
        }
        """;
      const string Source = """
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .AddBehavior(typeof(ConfigBehavior))
          .Map("ping")
            .WithHandler(() => "pong")
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitFull(Source, Library);
      await Task.CompletedTask;
    }

    public static async Task EndpointExplicitConstructorIConfigurationRoot_Should_EmitFullConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Mediator;
        using TimeWarp.Nuru;

        [NuruRoute("show")]
        public sealed class ShowCommand : ICommand<Unit>
        {
          public sealed class Handler : IRequestHandler<ShowCommand, Unit>
          {
            public Handler(IConfigurationRoot root)
            {
              _ = root;
            }

            public ValueTask<Unit> Handle(ShowCommand command, CancellationToken cancellationToken)
            {
              _ = command;
              _ = cancellationToken;
              return Unit.ValueTask;
            }
          }
        }

        NuruApp app = NuruApp.CreateBuilder()
          .DiscoverEndpoints()
          .Build();

        return await app.RunAsync(args);
        """;

      ShouldEmitFull(Source);
      await Task.CompletedTask;
    }

    public static async Task RegisteredServiceConstructorIConfiguration_Should_EmitFullConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.DependencyInjection;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .ConfigureServices(services => services.AddSingleton<IGreeter, Greeter>())
          .Map("greet")
            .WithHandler((IGreeter greeter) => greeter.Greet())
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);

        """;
      const string Library = """
        public interface IGreeter
        {
          string Greet();
        }

        public sealed class Greeter(Microsoft.Extensions.Configuration.IConfiguration configuration) : IGreeter
        {
          public string Greet() => configuration["Greeting"] ?? "";
        }
        """;

      ShouldEmitFull(Source + "\n" + Library);
      ShouldEmitFull(Source, Library);
      await Task.CompletedTask;
    }

    public static async Task HandleMethodWithoutNuruInterface_Should_EmitNoConfiguration()
    {
      const string Source = """
        using Microsoft.Extensions.Configuration;
        using TimeWarp.Nuru;

        NuruApp app = NuruApp.CreateBuilder()
          .Map("ping")
            .WithHandler(() => "pong")
            .AsQuery()
            .Done()
          .Build();

        return await app.RunAsync(args);

        public sealed class Handler
        {
          public string Handle(IConfiguration configuration) => configuration["k"] ?? "";
        }
        """;

      ShouldEmitNone(Source);
      await Task.CompletedTask;
    }
  }
}
