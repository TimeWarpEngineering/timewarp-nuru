#!/usr/bin/env -S dotnet --

#region Purpose
// Pins AttestationConfigResolver mode resolution: ResolveMode and the context-sensitive defaults of
// EffectiveMode (task 458-011).
#endregion

#region Design
// - Absent or blank gives a null Mode and no unrecognized value; the caller applies the default.
// - A blank value is not an explicit warn, and an unrecognized non-blank value never becomes Off; it is surfaced.
// - Recognized values match case-insensitively.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class AttestationModeResolutionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AttestationModeResolutionTests>();

  public static async Task Null_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode(null);

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Empty_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Whitespace_only_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("   ");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Off_resolves_to_off_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("off");

    attestationModeResolution.ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Warn_resolves_to_warn_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("warn");

    attestationModeResolution.ResolvedAttestationMode.ShouldBe(AttestationMode.Warn);
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Require_resolves_to_require_with_no_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("require");

    attestationModeResolution.ResolvedAttestationMode.ShouldBe(AttestationMode.Require);
    attestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Recognized_values_are_case_insensitive()
  {
    AttestationConfigResolver.ResolveMode("OFF").ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    AttestationConfigResolver.ResolveMode("Off").ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    AttestationConfigResolver.ResolveMode("WARN").ResolvedAttestationMode.ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.ResolveMode("Warn").ResolvedAttestationMode.ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.ResolveMode("REQUIRE").ResolvedAttestationMode.ShouldBe(AttestationMode.Require);
    AttestationConfigResolver.ResolveMode("Require").ResolvedAttestationMode.ShouldBe(AttestationMode.Require);

    AttestationConfigResolver.ResolveMode("OFF").UnrecognizedValue.ShouldBeNull();
    AttestationConfigResolver.ResolveMode("WARN").UnrecognizedValue.ShouldBeNull();
    AttestationConfigResolver.ResolveMode("REQUIRE").UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Recognized_values_tolerate_surrounding_whitespace()
  {
    AttestationModeResolution offAttestationModeResolution = AttestationConfigResolver.ResolveMode("  off  ");
    AttestationModeResolution requireAttestationModeResolution = AttestationConfigResolver.ResolveMode("  require  ");

    offAttestationModeResolution.ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    offAttestationModeResolution.UnrecognizedValue.ShouldBeNull();
    requireAttestationModeResolution.ResolvedAttestationMode.ShouldBe(AttestationMode.Require);
    requireAttestationModeResolution.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Typo_value_resolves_to_null_mode_and_surfaces_the_unrecognized_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("requiree");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBe("requiree");

    await Task.CompletedTask;
  }

  public static async Task Unrecognized_value_is_trimmed_before_being_surfaced()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("  bogus  ");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBe("bogus");

    await Task.CompletedTask;
  }

  public static async Task Completely_unrelated_value_resolves_to_null_mode_and_surfaces_the_value()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("enforce");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBe("enforce");

    await Task.CompletedTask;
  }

  public static async Task Typo_never_silently_becomes_off()
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode("of");

    attestationModeResolution.ResolvedAttestationMode.ShouldBeNull();
    attestationModeResolution.UnrecognizedValue.ShouldBe("of");
    AttestationConfigResolver.EffectiveMode(attestationModeResolution, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(attestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Blank_effective_mode_is_warn_for_pr_and_require_for_release()
  {
    AttestationModeResolution blankAttestationModeResolution = AttestationConfigResolver.ResolveMode(null);

    AttestationConfigResolver.EffectiveMode(blankAttestationModeResolution, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(blankAttestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Explicit_warn_is_warn_even_for_release_default_context()
  {
    AttestationModeResolution warnAttestationModeResolution = AttestationConfigResolver.ResolveMode("warn");

    AttestationConfigResolver.EffectiveMode(warnAttestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Warn);

    await Task.CompletedTask;
  }

  public static async Task Explicit_off_is_off_for_both_context_defaults()
  {
    AttestationModeResolution offAttestationModeResolution = AttestationConfigResolver.ResolveMode("off");

    AttestationConfigResolver.EffectiveMode(offAttestationModeResolution, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Off);
    AttestationConfigResolver.EffectiveMode(offAttestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Off);

    await Task.CompletedTask;
  }

  public static async Task Explicit_require_is_require_for_both_context_defaults()
  {
    AttestationModeResolution requireAttestationModeResolution = AttestationConfigResolver.ResolveMode("require");

    AttestationConfigResolver.EffectiveMode(requireAttestationModeResolution, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Require);
    AttestationConfigResolver.EffectiveMode(requireAttestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Typo_effective_mode_fail_open_on_pr_fail_closed_on_release()
  {
    AttestationModeResolution typoAttestationModeResolution = AttestationConfigResolver.ResolveMode("requiree");

    AttestationConfigResolver.EffectiveMode(typoAttestationModeResolution, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(typoAttestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Default_constants_match_locked_product_semantics()
  {
    AttestationConfigResolver.DefaultPrAttestationMode.ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.DefaultReleaseAttestationMode.ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }
}

}
