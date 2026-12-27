#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that generated route binding rejects undefined enum values, for plain and [Flags] enums.
#endregion

#region Design
// Normal (10) and High (20) would otherwise combine to Critical (30).
// Numeric input is rejected for [Flags] enums even when the number equals a defined combination (3 equals
// ReadWrite); a valid integer that maps to no defined member is rejected for plain enums.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
[TestTag("Enum")]
public class EnumUndefinedValueTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EnumUndefinedValueTests>();

  public enum Priority
  {
    Low = 0,
    Normal = 10,
    High = 20,
    Critical = 30
  }

  [Flags]
  public enum FilePermissions
  {
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    ReadWrite = 3
  }

  public static async Task Should_reject_plain_enum_names_that_combine_to_a_defined_member()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "Normal,High"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }

  public static async Task Should_reject_undefined_numeric_enum_value_positional()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "999"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }

  public static async Task Should_reject_undefined_numeric_enum_value_option()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority --priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "--priority", "999"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }

  public static async Task Should_reject_undefined_numeric_between_defined_values()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "25"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_accept_numeric_string_mapping_to_defined_member()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "10"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("priority:Normal").ShouldBeTrue();
  }

  public static async Task Should_accept_valid_enum_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "High"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("priority:High").ShouldBeTrue();
  }

  public static async Task Should_accept_valid_enum_name_case_insensitive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "HIGH"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("priority:High").ShouldBeTrue();
  }

  public static async Task Should_reject_non_parseable_enum_value()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "invalid"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }

  public static async Task Should_show_valid_values_in_error_message()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set-priority {priority:Priority}")
        .WithHandler((Priority priority) => $"priority:{priority}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set-priority", "999"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Low").ShouldBeTrue();
    testTerminal.ErrorContains("Normal").ShouldBeTrue();
    testTerminal.ErrorContains("High").ShouldBeTrue();
    testTerminal.ErrorContains("Critical").ShouldBeTrue();
  }

  public static async Task Should_accept_flags_single_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "Read"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("perm:Read").ShouldBeTrue();
  }

  public static async Task Should_accept_flags_comma_separated_names()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "Read,Write"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("perm:ReadWrite").ShouldBeTrue();
  }

  public static async Task Should_accept_flags_combination_case_insensitive()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "read,write"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("perm:ReadWrite").ShouldBeTrue();
  }

  public static async Task Should_accept_flags_combined_member_name()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "ReadWrite"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("perm:ReadWrite").ShouldBeTrue();
  }

  public static async Task Should_reject_flags_raw_numeric()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "12"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error").ShouldBeTrue();
  }

  public static async Task Should_reject_flags_comma_separated_numerics()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "1,2"]);

    exitCode.ShouldBe(1);
  }

  public static async Task Should_reject_flags_numeric_for_defined_combined_member()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("grant --perm {filePermissions:FilePermissions}")
        .WithHandler((FilePermissions filePermissions) => $"perm:{filePermissions}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["grant", "--perm", "3"]);

    exitCode.ShouldBe(1);
  }
}

}
