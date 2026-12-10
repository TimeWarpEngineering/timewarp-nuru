#!/usr/bin/env -S dotnet --
#:property EnableConfigurationBindingGenerator=true

#region Purpose
// Pins that the generator runs IValidateOptions<T> automatically when IOptions<T> is bound.
#endregion

#region Design
// Invalid-options tests use try/catch instead of Should.ThrowAsync because interceptors cannot intercept calls inside lambdas.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.OptionsValidation
{
  [TestTag("Generator")]
  [TestTag("IOptions")]
  [TestTag("Validation")]
  public class OptionsValidationTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<OptionsValidationTests>();

    public static async Task Should_pass_validation_with_valid_options()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test")
          .WithHandler(Handlers.TestHandler)
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["test"]);
      exitCode.ShouldBe(0);
    }

    public static async Task Should_throw_when_port_invalid()
    {
      string[] testArgs = ["test", "--Test:Port=0"];
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test")
          .WithHandler(Handlers.TestHandler)
          .Done()
        .Build();

      try
      {
        await nuruApp.RunAsync(testArgs);
        throw new ShouldAssertException("Expected OptionsValidationException but none was thrown");
      }
      catch (OptionsValidationException optionsValidationException)
      {
        optionsValidationException.Message.ShouldContain("Port must be between");
      }
    }

    public static async Task Should_throw_when_required_field_empty()
    {
      string[] testArgs = ["test", "--Test:Name="];
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test")
          .WithHandler(Handlers.TestHandler)
          .Done()
        .Build();

      try
      {
        await nuruApp.RunAsync(testArgs);
        throw new ShouldAssertException("Expected OptionsValidationException but none was thrown");
      }
      catch (OptionsValidationException optionsValidationException)
      {
        optionsValidationException.Message.ShouldContain("Name is required");
      }
    }

    public static async Task Should_report_multiple_validation_failures()
    {
      string[] testArgs = ["test", "--Test:Name=", "--Test:Port=0"];
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test")
          .WithHandler(Handlers.TestHandler)
          .Done()
        .Build();

      try
      {
        await nuruApp.RunAsync(testArgs);
        throw new ShouldAssertException("Expected OptionsValidationException but none was thrown");
      }
      catch (OptionsValidationException optionsValidationException)
      {
        optionsValidationException.Message.ShouldContain("Name is required");
        optionsValidationException.Message.ShouldContain("Port must be between");
      }
    }

    public static async Task Should_work_without_validator()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("unvalidated")
          .WithHandler(Handlers.UnvalidatedHandler)
          .Done()
        .Build();

      int exitCode = await nuruApp.RunAsync(["unvalidated"]);
      exitCode.ShouldBe(0);
    }
  }

  internal static class Handlers
  {
    internal static void TestHandler(IOptions<TestOptions> options)
    {
      _ = options.Value;
    }

    internal static void UnvalidatedHandler(IOptions<UnvalidatedOptions> options)
    {
      _ = options.Value;
    }
  }

  [ConfigurationKey("Test")]
  public class TestOptions
  {
    public string Name { get; set; } = "default";
    public int Port { get; set; } = 8080;
  }

  [ConfigurationKey("Unvalidated")]
  public class UnvalidatedOptions
  {
    public string Value { get; set; } = "anything";
  }

  public class TestOptionsValidator : IValidateOptions<TestOptions>
  {
    public ValidateOptionsResult Validate(string? name, TestOptions options)
    {
      ArgumentNullException.ThrowIfNull(options);

      List<string> failures = [];

      if (string.IsNullOrWhiteSpace(options.Name))
        failures.Add("Name is required");

      if (options.Port < 1 || options.Port > 65535)
        failures.Add("Port must be between 1 and 65535");

      return failures.Count > 0
        ? ValidateOptionsResult.Fail(failures)
        : ValidateOptionsResult.Success;
    }
  }
}
