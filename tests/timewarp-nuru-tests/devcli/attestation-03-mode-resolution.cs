#!/usr/bin/env -S dotnet --

#region Purpose
// Pins AttestationConfigResolver mode resolution: ResolveMode and the context-sensitive defaults of
// EffectiveMode (task 458-011).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

/// <summary>
/// Pure matrix for AttestationConfigResolver (kanban task 458-011): ResolveMode
/// returns nullable Mode + optional UnrecognizedValue; EffectiveMode applies
/// context-sensitive defaults (PR → Warn, release → Require). Blank is not
/// explicit warn; typos never become Off.
/// </summary>
[TestTag("DevCli")]
public class AttestationModeResolutionTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AttestationModeResolutionTests>();

  // --- Absent/blank -> Mode null, no unrecognized (caller applies default) ---

  public static async Task Null_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode(null);

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Empty_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Whitespace_only_mode_resolves_to_null_mode_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("   ");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  // --- Recognized values (case-insensitive) -> no unrecognized ---

  public static async Task Off_resolves_to_off_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("off");

    result.ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    result.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Warn_resolves_to_warn_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("warn");

    result.ResolvedAttestationMode.ShouldBe(AttestationMode.Warn);
    result.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  public static async Task Require_resolves_to_require_with_no_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("require");

    result.ResolvedAttestationMode.ShouldBe(AttestationMode.Require);
    result.UnrecognizedValue.ShouldBeNull();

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
    AttestationModeResolution off = AttestationConfigResolver.ResolveMode("  off  ");
    AttestationModeResolution require = AttestationConfigResolver.ResolveMode("  require  ");

    off.ResolvedAttestationMode.ShouldBe(AttestationMode.Off);
    off.UnrecognizedValue.ShouldBeNull();
    require.ResolvedAttestationMode.ShouldBe(AttestationMode.Require);
    require.UnrecognizedValue.ShouldBeNull();

    await Task.CompletedTask;
  }

  // --- Unrecognized non-blank -> Mode null + surface value (never Off) ---

  public static async Task Typo_value_resolves_to_null_mode_and_surfaces_the_unrecognized_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("requiree");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBe("requiree");

    await Task.CompletedTask;
  }

  public static async Task Unrecognized_value_is_trimmed_before_being_surfaced()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("  bogus  ");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBe("bogus");

    await Task.CompletedTask;
  }

  public static async Task Completely_unrelated_value_resolves_to_null_mode_and_surfaces_the_value()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("enforce");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBe("enforce");

    await Task.CompletedTask;
  }

  public static async Task Typo_never_silently_becomes_off()
  {
    AttestationModeResolution result = AttestationConfigResolver.ResolveMode("of");

    result.ResolvedAttestationMode.ShouldBeNull();
    result.UnrecognizedValue.ShouldBe("of");
    AttestationConfigResolver.EffectiveMode(result, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(result, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  // --- EffectiveMode + context defaults ---

  public static async Task Blank_effective_mode_is_warn_for_pr_and_require_for_release()
  {
    AttestationModeResolution blank = AttestationConfigResolver.ResolveMode(null);

    AttestationConfigResolver.EffectiveMode(blank, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(blank, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Explicit_warn_is_warn_even_for_release_default_context()
  {
    AttestationModeResolution warn = AttestationConfigResolver.ResolveMode("warn");

    AttestationConfigResolver.EffectiveMode(warn, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Warn);

    await Task.CompletedTask;
  }

  public static async Task Explicit_off_is_off_for_both_context_defaults()
  {
    AttestationModeResolution off = AttestationConfigResolver.ResolveMode("off");

    AttestationConfigResolver.EffectiveMode(off, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Off);
    AttestationConfigResolver.EffectiveMode(off, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Off);

    await Task.CompletedTask;
  }

  public static async Task Explicit_require_is_require_for_both_context_defaults()
  {
    AttestationModeResolution require = AttestationConfigResolver.ResolveMode("require");

    AttestationConfigResolver.EffectiveMode(require, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Require);
    AttestationConfigResolver.EffectiveMode(require, AttestationConfigResolver.DefaultReleaseAttestationMode)
      .ShouldBe(AttestationMode.Require);

    await Task.CompletedTask;
  }

  public static async Task Typo_effective_mode_fail_open_on_pr_fail_closed_on_release()
  {
    AttestationModeResolution typo = AttestationConfigResolver.ResolveMode("requiree");

    AttestationConfigResolver.EffectiveMode(typo, AttestationConfigResolver.DefaultPrAttestationMode)
      .ShouldBe(AttestationMode.Warn);
    AttestationConfigResolver.EffectiveMode(typo, AttestationConfigResolver.DefaultReleaseAttestationMode)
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

} // namespace TimeWarp.Nuru.Tests.DevCli
