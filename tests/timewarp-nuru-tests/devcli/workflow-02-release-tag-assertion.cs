#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the release-gate tag assertion of the dev CLI workflow command on a release event.
#endregion

#region Design
// - On a release event the triggering tag must equal "v" plus the Version in source/Directory.Build.props, or the
//   release aborts.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class ReleaseTagAssertionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReleaseTagAssertionTests>();

  public static async Task Exact_match_passes()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("v1.2.3", "1.2.3");
    tagAssertionResult.IsValid.ShouldBeTrue();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    tagAssertionResult.Error.ShouldBeNull();
    await Task.CompletedTask;
  }

  public static async Task Mismatch_fails_with_both_values_in_error()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("v1.2.3", "1.2.4");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.4");
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("v1.2.3");
    tagAssertionResult.Error.ShouldContain("v1.2.4");
    await Task.CompletedTask;
  }

  public static async Task Missing_leading_v_fails()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("1.2.3", "1.2.3");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    await Task.CompletedTask;
  }

  public static async Task Case_sensitive_uppercase_v_fails()
  {
    TagAssertion.Validate("V1.2.3", "1.2.3").IsValid.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Null_ref_name_fails_with_env_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate(null, "1.2.3");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("GITHUB_REF_NAME");
    await Task.CompletedTask;
  }

  public static async Task Empty_ref_name_fails_with_env_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("", "1.2.3");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("GITHUB_REF_NAME");
    await Task.CompletedTask;
  }

  public static async Task Whitespace_ref_name_fails_with_env_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("   ", "1.2.3");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("GITHUB_REF_NAME");
    await Task.CompletedTask;
  }

  public static async Task Null_props_version_fails_with_props_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("v1.2.3", null);
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBeNull();
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("Directory.Build.props");
    await Task.CompletedTask;
  }

  public static async Task Empty_props_version_fails_with_props_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("v1.2.3", "");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBeNull();
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("Directory.Build.props");
    await Task.CompletedTask;
  }

  public static async Task Whitespace_props_version_fails_with_props_message()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("v1.2.3", "   ");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBeNull();
    tagAssertionResult.Error.ShouldNotBeNull();
    tagAssertionResult.Error.ShouldContain("Directory.Build.props");
    await Task.CompletedTask;
  }

  public static async Task Branch_name_master_fails()
  {
    TagAssertionResult tagAssertionResult = TagAssertion.Validate("master", "1.2.3");
    tagAssertionResult.IsValid.ShouldBeFalse();
    tagAssertionResult.ExpectedTag.ShouldBe("v1.2.3");
    await Task.CompletedTask;
  }
}

}
