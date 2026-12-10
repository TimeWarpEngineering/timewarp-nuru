#!/usr/bin/env -S dotnet --
#:property EnableConfigurationBindingGenerator=true

#region Purpose
// Pins that an endpoint Handler constructor receives IOptions<T> from configuration,
// the same binding a Fluent delegate parameter already gets (task 591-004).
#endregion

#region Design
// Map<T>() keeps this file out of other apps in the Jaribu multi assembly (NURU_A003).
// Types are prefixed E591 so they do not collide with generator-13's DatabaseOptions.
// Validation uses try/catch: interceptors cannot intercept a call inside a lambda (#367).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.EndpointHandlerIOptions
{
  [TestTag("Generator")]
  [TestTag("IOptions")]
  [TestTag("Endpoints")]
  public class EndpointHandlerIOptionsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<EndpointHandlerIOptionsTests>();

    public static async Task Should_bind_endpoint_constructor_options_from_convention_section()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["e591-show-db", "--E591Database:Host=myhost", "--E591Database:Port=3306"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<E591ShowDatabaseCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Host: myhost").ShouldBeTrue();
      testTerminal.OutputContains("Port: 3306").ShouldBeTrue();
    }

    public static async Task Should_bind_endpoint_constructor_options_from_attribute_section()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["e591-show-api", "--E591Api:Endpoint=https://test.com", "--E591Api:TimeoutSeconds=60"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<E591ShowApiCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Endpoint: https://test.com").ShouldBeTrue();
      testTerminal.OutputContains("Timeout: 60").ShouldBeTrue();
    }

    public static async Task Should_use_default_when_endpoint_constructor_section_missing()
    {
      using TestTerminal testTerminal = new();

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<E591ShowDatabaseCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(["e591-show-db"]);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Host: localhost").ShouldBeTrue();
      testTerminal.OutputContains("Port: 5432").ShouldBeTrue();
    }

    public static async Task Should_throw_when_endpoint_constructor_options_fail_validation()
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<E591ValidatedCommand>()
        .Build();

      try
      {
        await nuruApp.RunAsync(["e591-validated", "--E591Checked:Port=0"]);
        throw new ShouldAssertException("Expected OptionsValidationException but none was thrown");
      }
      catch (OptionsValidationException optionsValidationException)
      {
        optionsValidationException.Message.ShouldContain("Port must be between");
      }
    }

    public static async Task Should_bind_endpoint_constructor_options_on_direct_invoke()
    {
      using TestTerminal testTerminal = new();
      string[] testArgs = ["e591-direct-db", "--E591Database:Host=direct-host"];

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .UseDirectInvoke()
        .Map<E591DirectDatabaseCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(testArgs);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains("Host: direct-host").ShouldBeTrue();
    }
  }
}

public class E591DatabaseOptions
{
  public string Host { get; set; } = "localhost";
  public int Port { get; set; } = 5432;
}

[ConfigurationKey("E591Api")]
public class E591ApiSettings
{
  public string Endpoint { get; set; } = "https://api.example.com";
  public int TimeoutSeconds { get; set; } = 30;
}

[ConfigurationKey("E591Checked")]
public class E591CheckedOptions
{
  public int Port { get; set; } = 8080;
}

public class E591CheckedOptionsValidator : IValidateOptions<E591CheckedOptions>
{
  public ValidateOptionsResult Validate(string? name, E591CheckedOptions options)
  {
    ArgumentNullException.ThrowIfNull(options);

    if (options.Port < 1 || options.Port > 65535)
      return ValidateOptionsResult.Fail("Port must be between 1 and 65535");

    return ValidateOptionsResult.Success;
  }
}

[NuruRoute("e591-show-db")]
public sealed class E591ShowDatabaseCommand : ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal, IOptions<E591DatabaseOptions> options)
    : IRequestHandler<E591ShowDatabaseCommand, Unit>
  {
    public async ValueTask<Unit> Handle(E591ShowDatabaseCommand command, CancellationToken cancellationToken)
    {
      _ = command;
      await terminal.WriteLineAsync($"Host: {options.Value.Host}, Port: {options.Value.Port}").ConfigureAwait(false);
      return Unit.Value;
    }
  }
}

[NuruRoute("e591-show-api")]
public sealed class E591ShowApiCommand : ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal, IOptions<E591ApiSettings> options)
    : IRequestHandler<E591ShowApiCommand, Unit>
  {
    public async ValueTask<Unit> Handle(E591ShowApiCommand command, CancellationToken cancellationToken)
    {
      _ = command;
      await terminal.WriteLineAsync($"Endpoint: {options.Value.Endpoint}, Timeout: {options.Value.TimeoutSeconds}").ConfigureAwait(false);
      return Unit.Value;
    }
  }
}

[NuruRoute("e591-validated")]
public sealed class E591ValidatedCommand : ICommand<Unit>
{
  public sealed class Handler(IOptions<E591CheckedOptions> options) : IRequestHandler<E591ValidatedCommand, Unit>
  {
    public ValueTask<Unit> Handle(E591ValidatedCommand command, CancellationToken cancellationToken)
    {
      _ = command;
      _ = options.Value;
      return Unit.ValueTask;
    }
  }
}

[NuruRoute("e591-direct-db")]
public sealed class E591DirectDatabaseCommand : ICommand<Unit>
{
  public sealed class Handler(ITerminal terminal, IOptions<E591DatabaseOptions> options)
    : IRequestHandler<E591DirectDatabaseCommand, Unit>
  {
    public async ValueTask<Unit> Handle(E591DirectDatabaseCommand command, CancellationToken cancellationToken)
    {
      _ = command;
      await terminal.WriteLineAsync($"Host: {options.Value.Host}").ConfigureAwait(false);
      return Unit.Value;
    }
  }
}
