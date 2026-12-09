#!/usr/bin/env -S dotnet --

#region Purpose
// Pins EnumCompletionSource, which supplies completion candidates from an enum's values.
#endregion

#region Design
// - Without a DescriptionAttribute a candidate's description falls back to "Value: {numeric_value}".
// - Candidates sort alphabetically with StringComparer.Ordinal.
// - Enum values wider than Int32 (a long, ulong, or a value above Int64.MaxValue) must render as decimal strings
//   without throwing; Convert.ToInt32 and Convert.ToInt64 overflowed on them.
// - The completion context does not affect which enum values are extracted.
#endregion

using System.ComponentModel;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Completion.EnumSource
{

[TestTag("Completion")]
public class EnumSourceTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<EnumSourceTests>();

  public static async Task Should_extract_all_enum_values()
  {
    EnumCompletionSource<TestEnvironment> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Count.ShouldBe(4);
    completions.Any(c => c.Value == "Development").ShouldBeTrue();
    completions.Any(c => c.Value == "Staging").ShouldBeTrue();
    completions.Any(c => c.Value == "Production").ShouldBeTrue();
    completions.Any(c => c.Value == "Testing").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_extract_descriptions_from_attribute()
  {
    EnumCompletionSource<DeploymentMode> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    CompletionCandidate fast = completions.First(c => c.Value == "Fast");
    fast.Description.ShouldBe("Fast deployment without health checks");

    CompletionCandidate standard = completions.First(c => c.Value == "Standard");
    standard.Description.ShouldBe("Standard deployment with rolling updates");

    CompletionCandidate blueGreen = completions.First(c => c.Value == "BlueGreen");
    blueGreen.Description.ShouldBe("Blue-green deployment with zero downtime");

    CompletionCandidate canary = completions.First(c => c.Value == "Canary");
    canary.Description.ShouldBe("Canary deployment with gradual rollout");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_without_description_attribute()
  {
    EnumCompletionSource<TestEnvironment> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.All(c => c.Description!.StartsWith("Value:", StringComparison.Ordinal)).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_mixed_descriptions()
  {
    EnumCompletionSource<LogLevel> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    CompletionCandidate debug = completions.First(c => c.Value == "Debug");
    debug.Description.ShouldBe("Detailed debug information");

    CompletionCandidate info = completions.First(c => c.Value == "Info");
    info.Description.ShouldBe("Informational messages");

    CompletionCandidate warning = completions.First(c => c.Value == "Warning");
    warning.Description.ShouldStartWith("Value:");

    CompletionCandidate error = completions.First(c => c.Value == "Error");
    error.Description.ShouldBe("Error conditions");

    await Task.CompletedTask;
  }

  public static async Task Should_return_candidates_in_alphabetical_order()
  {
    EnumCompletionSource<DeploymentMode> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions[0].Value.ShouldBe("BlueGreen");
    completions[1].Value.ShouldBe("Canary");
    completions[2].Value.ShouldBe("Fast");
    completions[3].Value.ShouldBe("Standard");

    await Task.CompletedTask;
  }

  public static async Task Should_set_correct_completion_type()
  {
    EnumCompletionSource<TestEnvironment> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.All(c => c.CompletionType == CompletionType.Parameter).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_single_value()
  {
    EnumCompletionSource<SingleValueEnum> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Count.ShouldBe(1);
    completions[0].Value.ShouldBe("OnlyValue");

    await Task.CompletedTask;
  }

  public static async Task Should_preserve_pascal_case_in_enum_value_names()
  {
    EnumCompletionSource<DeploymentMode> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Any(c => c.Value == "BlueGreen").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_explicit_numeric_values()
  {
    EnumCompletionSource<ExplicitValuesEnum> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Count.ShouldBe(3);
    completions.Any(c => c.Value == "First").ShouldBeTrue();
    completions.Any(c => c.Value == "Second").ShouldBeTrue();
    completions.Any(c => c.Value == "Third").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_long_underlying_type_exceeding_int32_range()
  {
    EnumCompletionSource<WideLongEnum> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Any(c => c.Value == "HighBit").ShouldBeTrue();
    CompletionCandidate highBit = completions.First(c => c.Value == "HighBit");
    highBit.Description.ShouldBe("Value: 2147483648");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_ulong_underlying_type_exceeding_int32_range()
  {
    EnumCompletionSource<WideUlongEnum> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    completions.Any(c => c.Value == "HighBit").ShouldBeTrue();
    CompletionCandidate highBit = completions.First(c => c.Value == "HighBit");
    highBit.Description.ShouldBe("Value: 2147483648");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_ulong_value_exceeding_int64_range()
  {
    EnumCompletionSource<WideUlongEnum> source = new();
    CompletionContext context = CreateContext();

    List<CompletionCandidate> completions = [.. source.GetCompletions(context)];

    CompletionCandidate topBit = completions.First(c => c.Value == "TopBit");
    topBit.Description.ShouldBe("Value: 9223372036854775808");

    await Task.CompletedTask;
  }

  public static async Task Should_ignore_context_parameter()
  {
    EnumCompletionSource<TestEnvironment> source = new();
    CompletionContext context1 = CreateContext("arg1", "arg2");
    CompletionContext context2 = CreateContext("different", "args");

    List<CompletionCandidate> completions1 = [.. source.GetCompletions(context1)];
    List<CompletionCandidate> completions2 = [.. source.GetCompletions(context2)];

    completions1.Count.ShouldBe(completions2.Count);
    completions1.Select(c => c.Value).ShouldBe(completions2.Select(c => c.Value));

    await Task.CompletedTask;
  }

  private static CompletionContext CreateContext(params string[] args)
  {
    return new CompletionContext(
      Args: args.Length > 0 ? args : ["app"],
      CursorPosition: args.Length > 0 ? args.Length : 1
    );
  }
}

enum TestEnvironment
{
  Development,
  Staging,
  Production,
  Testing
}

enum DeploymentMode
{
  [Description("Fast deployment without health checks")]
  Fast,

  [Description("Standard deployment with rolling updates")]
  Standard,

  [Description("Blue-green deployment with zero downtime")]
  BlueGreen,

  [Description("Canary deployment with gradual rollout")]
  Canary
}

enum LogLevel
{
  [Description("Detailed debug information")]
  Debug,

  [Description("Informational messages")]
  Info,

  Warning,

  [Description("Error conditions")]
  Error
}

enum SingleValueEnum
{
  OnlyValue
}

enum ExplicitValuesEnum
{
  First = 10,
  Second = 20,
  Third = 30
}

enum WideLongEnum : long
{
  Low = 1L,
  HighBit = 0x80000000L
}

[Flags]
enum WideUlongEnum : ulong
{
  None = 0UL,
  Low = 1UL,
  HighBit = 0x80000000UL,
  TopBit = 0x8000000000000000UL
}

}
