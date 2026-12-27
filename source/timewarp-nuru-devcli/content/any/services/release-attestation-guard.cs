#region Purpose
// Pure verdict for the `dev release` attestation guard (kanban task 592): turns the
// effective attestation mode and the verify outcome for the release target's tree into
// pass / warn / refuse / skipped with the operator-facing lines. No process execution;
// release-command.guards.cs runs AttestationVerifyRunner and prints these lines.
#endregion
#region Design
// Mode: the same effective mode the `release: published` job uses, so a local pass
// means the job's attestation gate passes too. That job runs `dev workflow` with no
// --attestation flag, so the mode is dev.jsonc attestation.mode with the
// release default (AttestationConfigResolver.DefaultReleaseAttestationMode = require) when unset,
// and a typo also falls back to require (ResolveReleaseMode).
//
// Off: the caller does not verify at all; the verdict is Skipped with one line.
// Valid: Pass, `✓ target tree <sha12> attested (key_id=…)`.
// Anything else: Refuse under require, Warn under warn, with the same block — target
// commit, its tree, the status name, the detail when there is one, and the remedy.
//
// Remedy by status: FetchFailed → retry; UnknownKey → update TimeWarp.Nuru.DevCli (the key registry is
// baked into this package); VerifierUnavailable → install openssl; every other
// status (NoNote, RefMissing, ParseFailure, TreeMismatch, BadSignature) → attest the
// target's tree with `ganda repo attest` (which pushes refs/notes/ganda-audit). When
// the target is HEAD that is pull master and attest. When the target is behind HEAD
// (kanban-only commits after it, task 543), HEAD's tree is a different tree, so the
// remedy attests from a scratch branch at the target sha tracking origin/master and
// deletes the branch after — the manual recovery used for 4.0.0-beta.13 to beta.15.
#endregion

namespace DevCli;

internal enum ReleaseAttestationGuardKind
{
  Skipped,

  Pass,

  Warn,

  Refuse
}

internal sealed record ReleaseAttestationGuardVerdict(ReleaseAttestationGuardKind ReleaseAttestationGuardKind, IReadOnlyList<string> Lines);

internal static class ReleaseAttestationGuard
{
  public static (AttestationMode Mode, string? Warning) ResolveReleaseMode(string? rawMode)
  {
    AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode(rawMode);
    AttestationMode attestationMode = AttestationConfigResolver.EffectiveMode(attestationModeResolution, AttestationConfigResolver.DefaultReleaseAttestationMode);

    string? warning = attestationModeResolution.UnrecognizedValue is null
      ? null
      : $"Warning: unrecognized attestation.mode '{attestationModeResolution.UnrecognizedValue}' — treating as 'require'. Valid values: off, warn, require.";

    return (attestationMode, warning);
  }

  public static ReleaseAttestationGuardVerdict Check
  (
    AttestationMode attestationMode,
    string targetSha,
    string headSha,
    AttestationVerifyOutcome? attestationVerifyOutcome
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(targetSha);
    ArgumentException.ThrowIfNullOrWhiteSpace(headSha);

    if (attestationMode == AttestationMode.Off)
    {
      return new ReleaseAttestationGuardVerdict(ReleaseAttestationGuardKind.Skipped, ["attestation skipped (attestation.mode=off)"]);
    }

    ArgumentNullException.ThrowIfNull(attestationVerifyOutcome);

    if (attestationVerifyOutcome.AttestationVerificationStatus == AttestationVerificationStatus.Valid)
    {
      return new ReleaseAttestationGuardVerdict(
        ReleaseAttestationGuardKind.Pass,
        [$"✓ target tree {Sha12(attestationVerifyOutcome.Tree)} attested (key_id={attestationVerifyOutcome.KeyId ?? "(unknown)"})"]);
    }

    bool targetIsHead = string.Equals(targetSha, headSha, StringComparison.Ordinal);
    List<string> lines = [];

    string reason = attestationVerifyOutcome.AttestationVerificationStatus == AttestationVerificationStatus.FetchFailed
      ? "could not be verified because fetching attestation notes failed"
      : "is not attested";
    string decision = attestationMode == AttestationMode.Require
      ? "refusing before the tag."
      : "attestation.mode=warn, continuing.";
    lines.Add($"release target {Sha12(targetSha)} {reason} ({attestationVerifyOutcome.AttestationVerificationStatus}) — {decision}");

    lines.Add($"  commit: {targetSha}");
    lines.Add($"  tree:   {attestationVerifyOutcome.Tree ?? "(unknown)"}");
    lines.Add($"  status: {attestationVerifyOutcome.AttestationVerificationStatus}");

    if (!string.IsNullOrWhiteSpace(attestationVerifyOutcome.Detail))
    {
      lines.Add($"  detail: {attestationVerifyOutcome.Detail}");
    }

    if (attestationMode == AttestationMode.Require)
    {
      lines.Add("  The release: published job verifies this tree with attestation.mode=require and would abort after the tag and GitHub Release exist.");
    }

    lines.AddRange(Remedy(attestationVerifyOutcome, targetSha, targetIsHead));

    ReleaseAttestationGuardKind releaseAttestationGuardKind = attestationMode == AttestationMode.Require
      ? ReleaseAttestationGuardKind.Refuse
      : ReleaseAttestationGuardKind.Warn;

    return new ReleaseAttestationGuardVerdict(releaseAttestationGuardKind, lines);
  }

  private static IEnumerable<string> Remedy(AttestationVerifyOutcome attestationVerifyOutcome, string targetSha, bool targetIsHead)
  {
    switch (attestationVerifyOutcome.AttestationVerificationStatus)
    {
      case AttestationVerificationStatus.FetchFailed:
        yield return "  Remedy: check access to origin and try again with dev release.";
        yield break;

      case AttestationVerificationStatus.UnknownKey:
        yield return $"  Remedy: update TimeWarp.Nuru.DevCli so its key registry knows key_id '{attestationVerifyOutcome.KeyId ?? "(unknown)"}', then rerun dev release.";
        yield break;

      case AttestationVerificationStatus.VerifierUnavailable:
        yield return "  Remedy: install openssl, then rerun dev release.";
        yield break;
    }

    if (targetIsHead)
    {
      yield return "  Remedy: HEAD is the target. Pull master, attest, rerun:";
      yield return "    git pull --ff-only";
      yield return "    ganda repo attest";
      yield return "    dev release";
      yield break;
    }

    string branch = $"attest-{Sha12(targetSha)}";
    yield return "  Remedy: the target is behind HEAD, so HEAD's tree is not the target's tree. Attest the target from a scratch branch:";
    yield return $"    git switch -c {branch} {targetSha}";
    yield return "    git branch --set-upstream-to=origin/master";
    yield return "    ganda repo attest";
    yield return $"    git switch master && git branch -D {branch}";
    yield return "    dev release";
  }

  private static string Sha12(string? sha)
  {
    if (string.IsNullOrEmpty(sha))
    {
      return "(unknown)";
    }

    return sha.Length > 12 ? sha[..12] : sha;
  }
}
