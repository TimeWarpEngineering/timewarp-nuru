#region Purpose
// Process half of the ganda-audit attestation verify (kanban tasks 458-010, 592): fetch
// refs/notes/ganda-audit, resolve a commit's tree, read its note, run the pure
// AttestationVerifier.Evaluate and, when it says ReadyToVerify, the openssl Ed25519
// check. One implementation for `dev workflow` (repo-local, HEAD) and `dev release`
// (the selected release target), so the local guard and the release job agree.
#endregion
#region Design
// Moved out of tools/dev-cli/endpoints/workflow-command.attestation.cs (task 592).
// The tree is resolved from a commit-ish (`<commitish>^{tree}`), not hard-wired to
// HEAD: `dev release` may tag a commit behind HEAD (kanban-only walk, task 543), and
// a note on HEAD's tree must not satisfy that target.
//
// Never throws for an attestation-shaped failure: every branch returns a distinct
// AttestationVerifyOutcome status. Only an unresolvable `<commitish>^{tree}` throws
// InvalidOperationException (a broken checkout, not an attestation verdict).
//
// RefMissing vs NoNote: the fetch and notes-show calls match English stderr
// ("couldn't find remote ref", "no note found"); both pin LC_ALL=C and LANG=C on the
// child process so the match is locale-stable. Either verdict is fail-closed; this
// only sharpens the message. The fetch is best-effort: a repo with no origin (a test
// fixture) or no notes ref on origin still reads local notes.
//
// openssl: no pure-.NET Ed25519 verify exists in the BCL (attestation-verifier.cs
// Design region), so the signature check shells out to
// `openssl pkeyutl -verify -pubin -rawin`. A missing binary is VerifierUnavailable.
//
// keyOverride is the test seam AttestationVerifier.Evaluate already has: production
// callers omit it; tests pass a throwaway key generated with openssl.
#endregion

namespace DevCli;

/// <summary>
/// Outcome of <see cref="AttestationVerifyRunner.VerifyAsync"/>: any
/// <see cref="AttestationVerificationStatus"/> except
/// <see cref="AttestationVerificationStatus.ReadyToVerify"/>, the tree checked, and the
/// note fields parsed far enough to cite (null when no note was parsed).
/// </summary>
internal sealed record AttestationVerifyOutcome(
  AttestationVerificationStatus AttestationVerificationStatus,
  string? Tree,
  string? CheckSet,
  string? Ts,
  string? Detail,
  string? KeyId = null);

/// <summary>
/// Runs the git/openssl steps of the attestation verify around the pure
/// <see cref="AttestationVerifier"/>.
/// </summary>
internal static class AttestationVerifyRunner
{
  /// <summary>
  /// Verifies the ganda-audit note on the tree of <paramref name="commitish"/> in the
  /// repository at <paramref name="repoRoot"/>.
  /// </summary>
  /// <exception cref="InvalidOperationException">The tree of <paramref name="commitish"/> cannot be resolved.</exception>
  public static async Task<AttestationVerifyOutcome> VerifyAsync
  (
    string repoRoot,
    string commitish,
    IReadOnlyDictionary<string, string>? keyOverride = null,
    CancellationToken cancellationToken = default
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);
    ArgumentException.ThrowIfNullOrWhiteSpace(commitish);

    // (a) Best-effort forced fetch of the notes ref. Exit 128 with "couldn't find
    // remote ref" means origin has never been attested: RefMissing below, not a failure.
    CommandOutput fetchCommandOutput = await Shell.Builder("git")
      .WithArguments("fetch", "origin", $"+{AttestationVerifier.NotesRef}:{AttestationVerifier.NotesRef}")
      .WithWorkingDirectory(repoRoot)
      .WithEnvironmentVariable("LC_ALL", "C")
      .WithEnvironmentVariable("LANG", "C")
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    bool remoteNotesRefMissing = fetchCommandOutput.ExitCode == 128
      && fetchCommandOutput.Stderr.Contains("couldn't find remote ref", StringComparison.OrdinalIgnoreCase);

    // (b) The note is keyed by tree, not commit.
    CommandOutput treeCommandOutput = await Shell.Builder("git")
      .WithArguments("rev-parse", $"{commitish}^{{tree}}")
      .WithWorkingDirectory(repoRoot)
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    if (treeCommandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException($"Could not resolve the tree of {commitish} for attestation verify: {treeCommandOutput.Stderr.Trim()}");
    }

    string treeSha = treeCommandOutput.Stdout.Trim();

    // (c) Read the note for this tree.
    CommandOutput noteCommandOutput = await Shell.Builder("git")
      .WithArguments("notes", $"--ref={AttestationVerifier.NotesRefShort}", "show", treeSha)
      .WithWorkingDirectory(repoRoot)
      .WithEnvironmentVariable("LC_ALL", "C")
      .WithEnvironmentVariable("LANG", "C")
      .WithNoValidation()
      .CaptureAsync(cancellationToken)
      .ConfigureAwait(false);

    string? noteJson = noteCommandOutput.ExitCode == 0 ? noteCommandOutput.Stdout.Trim() : null;

    if (string.IsNullOrWhiteSpace(noteJson))
    {
      bool noLocalNote = noteCommandOutput.ExitCode == 1
        && noteCommandOutput.Stderr.Contains("no note found", StringComparison.OrdinalIgnoreCase);

      // RefMissing only when BOTH the remote ref and a local note are absent.
      AttestationVerificationStatus attestationVerificationStatus = remoteNotesRefMissing && noLocalNote
        ? AttestationVerificationStatus.RefMissing
        : AttestationVerificationStatus.NoNote;

      return new AttestationVerifyOutcome(attestationVerificationStatus, treeSha, null, null, null);
    }

    // (d) Pure evaluation: parse, schema/field checks, key lookup, tree match.
    AttestationEvaluation attestationEvaluation = AttestationVerifier.Evaluate(noteJson, treeSha, keyOverride);

    if (attestationEvaluation.AttestationVerificationStatus != AttestationVerificationStatus.ReadyToVerify)
    {
      return new AttestationVerifyOutcome(attestationEvaluation.AttestationVerificationStatus, treeSha, attestationEvaluation.AttestationNoteDto?.CheckSet, attestationEvaluation.AttestationNoteDto?.Ts, attestationEvaluation.Detail, attestationEvaluation.AttestationNoteDto?.KeyId);
    }

    // (e) Ed25519 verify via openssl.
    DirectoryInfo tempDirectoryInfo = Directory.CreateTempSubdirectory("dev-attest-");
    try
    {
      string payloadPath = Path.Combine(tempDirectoryInfo.FullName, "payload.bin");
      string sigPath = Path.Combine(tempDirectoryInfo.FullName, "sig.bin");
      string pemPath = Path.Combine(tempDirectoryInfo.FullName, "pub.pem");

      await File.WriteAllBytesAsync(payloadPath, attestationEvaluation.CanonicalBytes!, cancellationToken).ConfigureAwait(false);
      await File.WriteAllBytesAsync(sigPath, attestationEvaluation.SignatureBytes!, cancellationToken).ConfigureAwait(false);
      await File.WriteAllTextAsync(pemPath, attestationEvaluation.PublicKeyPem, cancellationToken).ConfigureAwait(false);

      CommandOutput verifyCommandOutput;
      try
      {
        verifyCommandOutput = await Shell.Builder("openssl")
          .WithArguments("pkeyutl", "-verify", "-pubin", "-inkey", pemPath, "-rawin", "-in", payloadPath, "-sigfile", sigPath)
          .WithNoValidation()
          .CaptureAsync(cancellationToken)
          .ConfigureAwait(false);
      }
      catch (System.ComponentModel.Win32Exception)
      {
        return new AttestationVerifyOutcome(
          AttestationVerificationStatus.VerifierUnavailable,
          treeSha,
          attestationEvaluation.AttestationNoteDto!.CheckSet,
          attestationEvaluation.AttestationNoteDto.Ts,
          "openssl could not be launched",
          attestationEvaluation.AttestationNoteDto.KeyId);
      }

      AttestationVerificationStatus finalAttestationVerificationStatus = verifyCommandOutput.ExitCode == 0
        ? AttestationVerificationStatus.Valid
        : AttestationVerificationStatus.BadSignature;

      return new AttestationVerifyOutcome(
        finalAttestationVerificationStatus,
        treeSha,
        attestationEvaluation.AttestationNoteDto!.CheckSet,
        attestationEvaluation.AttestationNoteDto.Ts,
        finalAttestationVerificationStatus == AttestationVerificationStatus.BadSignature ? verifyCommandOutput.Stderr.Trim() : null,
        attestationEvaluation.AttestationNoteDto.KeyId);
    }
    finally
    {
      tempDirectoryInfo.Delete(recursive: true);
    }
  }

  /// <summary>
  /// The one-line operator message for <paramref name="attestationVerifyOutcome"/>, used by the
  /// `dev workflow` PR/merge and release policy steps (task 458-010 guidance text).
  /// </summary>
  public static string Describe(AttestationVerifyOutcome attestationVerifyOutcome)
  {
    ArgumentNullException.ThrowIfNull(attestationVerifyOutcome);

    string shortTree = ShortSha(attestationVerifyOutcome.Tree);

    return attestationVerifyOutcome.AttestationVerificationStatus switch
    {
      AttestationVerificationStatus.Valid =>
        $"Attestation valid: check_set {ShortSha(attestationVerifyOutcome.CheckSet)} ts {attestationVerifyOutcome.Ts}",

      AttestationVerificationStatus.NoNote or AttestationVerificationStatus.RefMissing =>
        $"tree {shortTree} is unattested — pull master locally so ganda can attest (ganda repo attest)",

      AttestationVerificationStatus.UnknownKey =>
        $"tree {shortTree} attestation uses an unrecognized key_id — update TimeWarp.Nuru.DevCli ({attestationVerifyOutcome.Detail})",

      AttestationVerificationStatus.VerifierUnavailable =>
        "openssl not found — install openssl",

      AttestationVerificationStatus.TreeMismatch or AttestationVerificationStatus.BadSignature =>
        $"tree {shortTree} attestation invalid (possible tampering) — re-attest via ganda",

      AttestationVerificationStatus.ParseFailure =>
        $"tree {shortTree} attestation note could not be parsed ({attestationVerifyOutcome.Detail})",

      _ => $"tree {shortTree} attestation verification returned unexpected status '{attestationVerifyOutcome.AttestationVerificationStatus}'"
    };
  }

  private static string ShortSha(string? sha)
  {
    if (string.IsNullOrEmpty(sha))
    {
      return "(unknown)";
    }

    return sha.Length > 7 ? sha[..7] : sha;
  }
}
