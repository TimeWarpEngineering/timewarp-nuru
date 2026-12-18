#region Purpose
// Configuration model for the ganda-audit attestation verify step
//. Deserialized from dev.jsonc (DevCliConfigLocator) under
// the "attestation" key. AttestationConfigResolver is the pure, testable piece
// of mode interpretation — kept out of workflow-command.cs so a typo'd mode
// value has unit-test coverage instead of only being exercisable end-to-end.
// ResolveMode never applies a context default; EffectiveMode does, so PR/merge
// and release can share one resolver with different unset defaults.
#endregion
#region Design
// Mode has three meaningful values, all case-insensitive, one key for every
// pipeline mode (no separate prMode/releaseMode):
//   - "off": skip verify entirely (PR and release). One log line; no advisory
//     spam. For portable/no-ganda consumers and break-glass CLI override.
//   - "warn": run verify; non-Valid prints a loud advisory but never aborts
//     (PR may RepeatAdvisory before SUCCEEDED; release logs once).
//   - "require": run verify; non-Valid aborts the pipeline.
//
// Context-sensitive defaults when mode is blank/absent (TimeWarp-first):
//   - PR/merge: DefaultPrAttestationMode = Warn (nothing enforced org-wide until opt-in)
//   - release:  DefaultReleaseAttestationMode = Require (safe default for TimeWarp repos
//     that never set the key — preserves the earlier release hard-gate
//     behavior without every repo editing jsonc)
// Blank is NOT the same as explicit "warn": release blank → Require, while
// explicit "warn" → advisory on release too. That is why ResolveMode returns
// ResolvedAttestationMode = null for blank/absent and callers pass whenUnset to EffectiveMode.
//
// Unrecognized non-blank values (typos like "requiree"): ResolvedAttestationMode stays null so
// EffectiveMode still applies the context default — PR fail-open to Warn,
// release fail-closed to Require. UnrecognizedValue carries the trimmed raw
// string so the caller prints one warning naming it. Never silently Off
// (would disable the release gate by accident). Valid values message lists
// off, warn, require.
//
// CLI --attestation off|warn|require overrides config for that run only
// (precedence: CLI > config > context default). Empty CLI still overrides
// config (is not null check) and then resolves as blank → context default.
//
// Verify I/O (git notes, openssl) stays in attestation-verify-runner.cs; this file is
// pure mode policy only — no change to ganda signing or note format.
#endregion

namespace DevCli;

internal sealed class AttestationConfig
{
  public string? Mode { get; set; }
}

internal enum AttestationMode
{
  Off,

  Warn,

  Require
}

internal readonly record struct AttestationModeResolution(
  AttestationMode? ResolvedAttestationMode,
  string? UnrecognizedValue);

internal static class AttestationConfigResolver
{
  public const AttestationMode DefaultPrAttestationMode = AttestationMode.Warn;

  public const AttestationMode DefaultReleaseAttestationMode = AttestationMode.Require;

  public static AttestationModeResolution ResolveMode(string? rawMode)
  {
    if (string.IsNullOrWhiteSpace(rawMode))
    {
      return new AttestationModeResolution(null, null);
    }

    string trimmed = rawMode.Trim();

    if (string.Equals(trimmed, "off", StringComparison.OrdinalIgnoreCase))
    {
      return new AttestationModeResolution(AttestationMode.Off, null);
    }

    if (string.Equals(trimmed, "warn", StringComparison.OrdinalIgnoreCase))
    {
      return new AttestationModeResolution(AttestationMode.Warn, null);
    }

    if (string.Equals(trimmed, "require", StringComparison.OrdinalIgnoreCase))
    {
      return new AttestationModeResolution(AttestationMode.Require, null);
    }

    return new AttestationModeResolution(null, trimmed);
  }

  public static AttestationMode EffectiveMode(
    AttestationModeResolution attestationModeResolution,
    AttestationMode unsetAttestationMode)
    => attestationModeResolution.ResolvedAttestationMode ?? unsetAttestationMode;
}
