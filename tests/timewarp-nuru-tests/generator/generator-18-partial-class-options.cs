#!/usr/bin/env -S dotnet --

#region Purpose
// Pins generator handling of [Option] properties declared in partial class files.
#endregion

#region Design
// Options declared in a secondary partial file of a [NuruRoute] class must be discovered, not only those in the main file.
#endregion

#pragma warning disable CA1819 // Properties should not return arrays
#pragma warning disable CA1725 // Parameter names should match base declaration
#pragma warning disable CA1849 // Call async methods when in async method
#pragma warning disable CA1062 // Validate arguments of public methods
#pragma warning disable RCS1248 // Use pattern matching to check for null

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Generator.PartialClassOptions
{
  [TestTag("Generator")]
  [TestTag("PartialClass")]
  [TestTag("Bug406")]
  public class PartialClassOptionsTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<PartialClassOptionsTests>();

    public static async Task Should_recognize_options_in_partial_class()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map<PartialTestCommand>()
        .Build();

      int exitCode = await app.RunAsync(["partial-test", "--verbose", "--count", "5"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Verbose: True").ShouldBeTrue();
      terminal.OutputContains("Count: 5").ShouldBeTrue();
    }

    public static async Task Should_handle_partial_class_options_with_defaults()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map<PartialTestCommand>()
        .Build();

      int exitCode = await app.RunAsync(["partial-test"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Verbose: False").ShouldBeTrue();
      terminal.OutputContains("Count: 1").ShouldBeTrue();
    }

    public static async Task Should_handle_partial_class_options_short_forms()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map<PartialTestCommand>()
        .Build();

      int exitCode = await app.RunAsync(["partial-test", "-v", "-c", "10"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Verbose: True").ShouldBeTrue();
      terminal.OutputContains("Count: 10").ShouldBeTrue();
    }

    public static async Task Should_handle_mixed_options_from_both_files()
    {
      using TestTerminal terminal = new();

      NuruApp app = NuruApp.CreateBuilder()
        .UseTerminal(terminal)
        .Map<PartialTestCommand>()
        .Build();

      int exitCode = await app.RunAsync(["partial-test", "--name", "Test", "-v", "-c", "3"]);

      exitCode.ShouldBe(0);
      terminal.OutputContains("Name: Test").ShouldBeTrue();
      terminal.OutputContains("Verbose: True").ShouldBeTrue();
      terminal.OutputContains("Count: 3").ShouldBeTrue();
    }
  }
}

[NuruRoute("partial-test", Description = "Test partial class options")]
public sealed partial class PartialTestCommand : ICommand<Unit>
{
  [Option("name", "n", Description = "Name to display")]
  public string? Name { get; set; }

  public sealed class Handler(ITerminal terminal) : IRequestHandler<PartialTestCommand, Unit>
  {
    public ValueTask<Unit> Handle(PartialTestCommand command, CancellationToken ct)
    {
      string displayName = command.Name ?? "Default";
      terminal.WriteLine($"Name: {displayName}");
      terminal.WriteLine($"Verbose: {command.Verbose}");
      terminal.WriteLine($"Count: {command.Count}");
      return Unit.ValueTask;
    }
  }
}

public sealed partial class PartialTestCommand
{
  [Option("verbose", "v", Description = "Enable verbose output")]
  public bool Verbose { get; set; }

  [Option("count", "c", Description = "Number of items")]
  public int Count { get; set; } = 1;
}
