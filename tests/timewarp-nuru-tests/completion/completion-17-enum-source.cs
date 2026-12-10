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
    EnumCompletionSource<TestEnvironment> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Count.ShouldBe(4);
    completions.Any(c => c.Value == "Development").ShouldBeTrue();
    completions.Any(c => c.Value == "Staging").ShouldBeTrue();
    completions.Any(c => c.Value == "Production").ShouldBeTrue();
    completions.Any(c => c.Value == "Testing").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_extract_descriptions_from_attribute()
  {
    EnumCompletionSource<DeploymentMode> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    CompletionCandidate fastCompletionCandidate = completions.First(c => c.Value == "Fast");
    fastCompletionCandidate.Description.ShouldBe("Fast deployment without health checks");

    CompletionCandidate standardCompletionCandidate = completions.First(c => c.Value == "Standard");
    standardCompletionCandidate.Description.ShouldBe("Standard deployment with rolling updates");

    CompletionCandidate blueGreenCompletionCandidate = completions.First(c => c.Value == "BlueGreen");
    blueGreenCompletionCandidate.Description.ShouldBe("Blue-green deployment with zero downtime");

    CompletionCandidate canaryCompletionCandidate = completions.First(c => c.Value == "Canary");
    canaryCompletionCandidate.Description.ShouldBe("Canary deployment with gradual rollout");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_without_description_attribute()
  {
    EnumCompletionSource<TestEnvironment> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.All(c => c.Description!.StartsWith("Value:", StringComparison.Ordinal)).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_mixed_descriptions()
  {
    EnumCompletionSource<LogLevel> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    CompletionCandidate debugCompletionCandidate = completions.First(c => c.Value == "Debug");
    debugCompletionCandidate.Description.ShouldBe("Detailed debug information");

    CompletionCandidate infoCompletionCandidate = completions.First(c => c.Value == "Info");
    infoCompletionCandidate.Description.ShouldBe("Informational messages");

    CompletionCandidate warningCompletionCandidate = completions.First(c => c.Value == "Warning");
    warningCompletionCandidate.Description.ShouldStartWith("Value:");

    CompletionCandidate errorCompletionCandidate = completions.First(c => c.Value == "Error");
    errorCompletionCandidate.Description.ShouldBe("Error conditions");

    await Task.CompletedTask;
  }

  public static async Task Should_return_candidates_in_alphabetical_order()
  {
    EnumCompletionSource<DeploymentMode> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions[0].Value.ShouldBe("BlueGreen");
    completions[1].Value.ShouldBe("Canary");
    completions[2].Value.ShouldBe("Fast");
    completions[3].Value.ShouldBe("Standard");

    await Task.CompletedTask;
  }

  public static async Task Should_set_correct_completion_type()
  {
    EnumCompletionSource<TestEnvironment> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.All(c => c.CompletionType == CompletionType.Parameter).ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_single_value()
  {
    EnumCompletionSource<SingleValueEnum> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Count.ShouldBe(1);
    completions[0].Value.ShouldBe("OnlyValue");

    await Task.CompletedTask;
  }

  public static async Task Should_preserve_pascal_case_in_enum_value_names()
  {
    EnumCompletionSource<DeploymentMode> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Any(c => c.Value == "BlueGreen").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_explicit_numeric_values()
  {
    EnumCompletionSource<ExplicitValuesEnum> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Count.ShouldBe(3);
    completions.Any(c => c.Value == "First").ShouldBeTrue();
    completions.Any(c => c.Value == "Second").ShouldBeTrue();
    completions.Any(c => c.Value == "Third").ShouldBeTrue();

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_long_underlying_type_exceeding_int32_range()
  {
    EnumCompletionSource<WideLongEnum> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Any(c => c.Value == "HighBit").ShouldBeTrue();
    CompletionCandidate highBitCompletionCandidate = completions.First(c => c.Value == "HighBit");
    highBitCompletionCandidate.Description.ShouldBe("Value: 2147483648");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_enum_with_ulong_underlying_type_exceeding_int32_range()
  {
    EnumCompletionSource<WideUlongEnum> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    completions.Any(c => c.Value == "HighBit").ShouldBeTrue();
    CompletionCandidate highBitCompletionCandidate = completions.First(c => c.Value == "HighBit");
    highBitCompletionCandidate.Description.ShouldBe("Value: 2147483648");

    await Task.CompletedTask;
  }

  public static async Task Should_handle_ulong_value_exceeding_int64_range()
  {
    EnumCompletionSource<WideUlongEnum> enumCompletionSource = new();
    CompletionContext completionContext = CreateContext();

    List<CompletionCandidate> completions = [.. enumCompletionSource.GetCompletions(completionContext)];

    CompletionCandidate topBitCompletionCandidate = completions.First(c => c.Value == "TopBit");
    topBitCompletionCandidate.Description.ShouldBe("Value: 9223372036854775808");

    await Task.CompletedTask;
  }

  public static async Task Should_ignore_context_parameter()
  {
    EnumCompletionSource<TestEnvironment> enumCompletionSource = new();
    CompletionContext context1CompletionContext = CreateContext("arg1", "arg2");
    CompletionContext context2CompletionContext = CreateContext("different", "args");

    List<CompletionCandidate> completions1 = [.. enumCompletionSource.GetCompletions(context1CompletionContext)];
    List<CompletionCandidate> completions2 = [.. enumCompletionSource.GetCompletions(context2CompletionContext)];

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
