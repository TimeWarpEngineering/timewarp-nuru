#!/usr/bin/env -S dotnet --

#region Purpose
// Pins source-generated binding of the built-in string type constraint ({name:string}, {name:string?},
// --opt {value:string}), which binds the captured value with no conversion, as an untyped {name} does.
#endregion

#region Design
// Regression: the generator had no string branch in EmitTypeConversions. It emitted "No converter found for
// type constraint 'string'" and never declared the handler variable, so {message:string} failed with CS0103 in
// NuruGenerated.g.cs. Each test only compiles when the generator binds the string-typed value.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
public class StringTypeConstraintTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<StringTypeConstraintTests>();

  public static async Task Should_bind_string_typed_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {message:string}").WithHandler((string message) => $"message:{message}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["echo", "hello"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("message:hello").ShouldBeTrue();
  }

  public static async Task Should_bind_string_typed_parameter_with_uppercase_constraint()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("shout {message:String}").WithHandler((string message) => $"shout:{message}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["shout", "hey"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("shout:hey").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_string_typed_parameter_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name:string?}").WithHandler((string? name) => $"name:{name ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet", "Ada"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:Ada").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_string_typed_parameter_as_null_when_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("greet {name:string?}").WithHandler((string? name) => $"name:{name ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("name:NULL").ShouldBeTrue();
  }

  public static async Task Should_bind_string_typed_parameter_next_to_int_typed_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("repeat {text:string} {count:int}")
        .WithHandler((string text, int count) => $"text:{text},count:{count}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["repeat", "abc", "3"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("text:abc,count:3").ShouldBeTrue();
  }

  public static async Task Should_bind_string_typed_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("tag --label {label:string}").WithHandler((string label) => $"label:{label}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["tag", "--label", "release"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("label:release").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_string_typed_option_when_provided()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("note --title? {title:string?}").WithHandler((string? title) => $"title:{title ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["note", "--title", "draft"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("title:draft").ShouldBeTrue();
  }

  public static async Task Should_bind_optional_string_typed_option_as_null_when_omitted()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("note --title? {title:string?}").WithHandler((string? title) => $"title:{title ?? "NULL"}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["note"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("title:NULL").ShouldBeTrue();
  }
}

}
