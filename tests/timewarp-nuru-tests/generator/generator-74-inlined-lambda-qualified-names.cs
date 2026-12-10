#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Kanban 553: the generator inlines a delegate handler's body into TimeWarp.Nuru.Generated. The
// body used to be copied as syntax text, so a type that resolved only through the caller's
// namespace, a using inside the namespace block, or the enclosing class failed CS0103 there.
// Each test builds an app whose handler names such a type, with and without behaviors, and runs it.
#endregion

#region Design
// A compile error is the failure this file guards, so it runs in the CI multi-mode assembly: a
// regression breaks the whole CI build, not one test. Every route pattern carries a gen74 prefix
// and each app uses Map(), so no route collides with another file in that assembly.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.Gen74InlinedLambdaQualifiedNames
{
  using Microsoft.Extensions.DependencyInjection;
  using TimeWarp.Nuru.Tests.Generator.Gen74InlinedLambdaQualifiedNames.Helpers;

  [TestTag("Generator")]
  public class InlinedLambdaQualifiedNameTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<InlinedLambdaQualifiedNameTests>();

    public static async Task Should_resolve_a_namespace_type_in_an_expression_body_under_a_behavior()
    {
      Gen74Trace.CallsCollection.Clear();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddBehavior(typeof(Gen74Behavior))
        .Map("gen74-probe").WithHandler(() => Gen74Probe.Ping()).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen74-probe"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("pong").ShouldBeTrue();
      Gen74Trace.CallsCollection.ShouldContain("behavior:gen74-probe");
    }

    public static async Task Should_resolve_a_namespace_type_in_an_expression_body_without_behaviors()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("gen74-plain {name}").WithHandler((string name) => Gen74Format.Shout(name)).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen74-plain", "ada"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("ADA!").ShouldBeTrue();
    }

    public static async Task Should_resolve_types_static_members_and_extensions_in_a_block_body()
    {
      Gen74Trace.CallsCollection.Clear();
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddBehavior(typeof(Gen74Behavior))
        .Map("gen74-block {count:int}").WithHandler((int count) =>
        {
          Gen74Kind gen74Kind = count > 1 ? Gen74Kind.Many : Gen74Kind.One;
          List<Gen74Probe.Reading> readings = [new Gen74Probe.Reading(count)];
          Gen74Trace.CallsCollection.Add(typeof(Gen74Format).Name);
          return $"{gen74Kind}:{readings[0].Value}:{"x".Gen74Twice()}:{Gen74Probe.Limit}";
        }).AsCommand().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen74-block", "3"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Many:3:xx:10").ShouldBeTrue();
      Gen74Trace.CallsCollection.ShouldContain("Gen74Format");
      Gen74Trace.CallsCollection.ShouldContain("behavior:gen74-block {count:int}");
    }

    public static async Task Should_resolve_a_namespace_type_in_a_handler_that_takes_a_service()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .ConfigureServices(services => services.AddSingleton<IGen74Greeter, Gen74Greeter>())
        .AddBehavior(typeof(Gen74Behavior))
        .Map("gen74-greet {name}")
          .WithHandler((string name, IGen74Greeter greeter) => Gen74Format.Shout(greeter.Greet(name)))
          .AsQuery()
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen74-greet", "ada"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("HELLO ADA!").ShouldBeTrue();
    }

    public static async Task Should_resolve_an_unqualified_static_member_of_the_enclosing_class()
    {
      (int exitCode, string output) = await Gen74Probe.RunInnerAsync();

      exitCode.ShouldBe(0);
      output.ShouldContain("pong");
    }
  }

  public static class Gen74Probe
  {
    public const int Limit = 10;

    public static string Ping() => "pong";

    public static async Task<(int ExitCode, string Output)> RunInnerAsync()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddBehavior(typeof(Gen74Behavior))
        .Map("gen74-inner").WithHandler(() => Ping()).AsQuery().Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["gen74-inner"]);
      return (exitCode, testTerminal.Output);
    }

    public sealed record Reading(int Value);
  }

  public enum Gen74Kind
  {
    One,
    Many
  }

  public static class Gen74Trace
  {
    public static System.Collections.ObjectModel.Collection<string> CallsCollection { get; } = [];
  }

  public interface IGen74Greeter
  {
    string Greet(string name);
  }

  public sealed class Gen74Greeter : IGen74Greeter
  {
    public string Greet(string name) => $"hello {name}";
  }

  public sealed class Gen74Behavior : INuruBehavior
  {
    public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
    {
      ArgumentNullException.ThrowIfNull(behaviorContext);
      ArgumentNullException.ThrowIfNull(proceed);

      Gen74Trace.CallsCollection.Add($"behavior:{behaviorContext.CommandName}");
      await proceed();
    }
  }
}

namespace TimeWarp.Nuru.Tests.Generator.Gen74InlinedLambdaQualifiedNames.Helpers
{
  public static class Gen74Format
  {
    public static string Shout(string value)
    {
      ArgumentNullException.ThrowIfNull(value);
      return $"{value.ToUpperInvariant()}!";
    }

    public static string Gen74Twice(this string value) => value + value;
  }
}
