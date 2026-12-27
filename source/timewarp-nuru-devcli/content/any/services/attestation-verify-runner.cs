#region Purpose
// Process half of the ganda-audit attestation verify: fetch
// refs/notes/ganda-audit, resolve a commit's tree, read its note, run the pure
// AttestationVerifier.Evaluate and, when it says ReadyToVerify, the openssl Ed25519
// check. One implementation for `dev workflow` (repo-local, HEAD) and `dev release`
// (the selected release target), so the local guard and the release job agree.
#endregion
#region Design
// Moved out of tools/dev-cli/endpoints/workflow-command.attestation.cs.
// The tree is resolved from a commit-ish (`<commitish>^{tree}`), not hard-wired to
// HEAD: `dev release` may tag a commit behind HEAD in a kanban-only walk, and
// a note on HEAD's tree must not satisfy that target.
//
// Never throws for an attestation-shaped failure: every branch returns a distinct
// AttestationVerifyOutcome status. Only an unresolvable `<commitish>^{tree}` throws
// InvalidOperationException (a broken checkout, not an attestation verdict).
//
// RefMissing vs NoNote: the fetch and notes-show calls match English stderr
// ("couldn't find remote ref", "no note found"); both pin LC_ALL=C and LANG=C on the
// child process so the match is locale-stable. Either verdict is fail-closed; this
// only sharpens the message. Still check local notes after a failed fetch. If no
// note is available, preserve the fetch error instead of claiming the tree lacks one.
//
// openssl: no pure-.NET Ed25519 verify exists in the BCL (attestation-verifier.cs
// Design region), so the signature check shells out to
// `openssl pkeyutl -verify -pubin -rawin`. A missing binary is VerifierUnavailable.
//
// keyOverride is the test seam AttestationVerifier.Evaluate already has: production
// callers omit it; tests pass a throwaway key generated with openssl.
#endregion

namespace DevCli;

internal sealed record AttestationVerifyOutcome(
  AttestationVerificationStatus AttestationVerificationStatus,
  string? Tree,
  string? CheckSet,
  string? Ts,
  string? Detail,
  string? KeyId = null);

internal static class AttestationVerifyRunner
{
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
      if (fetchCommandOutput.ExitCode != 0 && !remoteNotesRefMissing)
      {
        using StringReader errorStringReader = new(fetchCommandOutput.Stderr.Trim());
        string detail = errorStringReader.ReadLine() ?? $"git fetch exited with code {fetchCommandOutput.ExitCode}";
        return new AttestationVerifyOutcome(AttestationVerificationStatus.FetchFailed, treeSha, null, null, detail);
      }

      bool noLocalNote = noteCommandOutput.ExitCode == 1
        && noteCommandOutput.Stderr.Contains("no note found", StringComparison.OrdinalIgnoreCase);

      AttestationVerificationStatus attestationVerificationStatus = remoteNotesRefMissing && noLocalNote
        ? AttestationVerificationStatus.RefMissing
        : AttestationVerificationStatus.NoNote;

      return new AttestationVerifyOutcome(attestationVerificationStatus, treeSha, null, null, null);
    }

    AttestationEvaluation attestationEvaluation = AttestationVerifier.Evaluate(noteJson, treeSha, keyOverride);

    if (attestationEvaluation.AttestationVerificationStatus != AttestationVerificationStatus.ReadyToVerify)
    {
      return new AttestationVerifyOutcome(attestationEvaluation.AttestationVerificationStatus, treeSha, attestationEvaluation.AttestationNoteDto?.CheckSet, attestationEvaluation.AttestationNoteDto?.Ts, attestationEvaluation.Detail, attestationEvaluation.AttestationNoteDto?.KeyId);
    }

    return await VerifySignatureAsync(treeSha, attestationEvaluation, cancellationToken).ConfigureAwait(false);
  }

  internal static async Task<AttestationVerifyOutcome> VerifySignatureAsync(
    string treeSha, AttestationEvaluation attestationEvaluation, CancellationToken cancellationToken)
  {
    DirectoryInfo tempDirectoryInfo = Directory.CreateTempSubdirectory("dev-attest-");
    try
    {
      string payloadPath = Path.Combine(tempDirectoryInfo.FullName, "payload.bin");
      string sigPath = Path.Combine(tempDirectoryInfo.FullName, "sig.bin");
      string pemPath = Path.Combine(tempDirectoryInfo.FullName, "pub.pem");

      await File.WriteAllBytesAsync(payloadPath, attestationEvaluation.CanonicalBytes!, cancellationToken).ConfigureAwait(false);
      await File.WriteAllBytesAsync(sigPath, attestationEvaluation.SignatureBytes!, cancellationToken).ConfigureAwait(false);
      await File.WriteAllTextAsync(pemPath, attestationEvaluation.PublicKeyPem, cancellationToken).ConfigureAwait(false);

      CommandOutput? verifyCommandOutput;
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
        verifyCommandOutput = null;
      }

      if (verifyCommandOutput?.NotFound != false)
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

  public static string Describe(AttestationVerifyOutcome attestationVerifyOutcome, bool isPullRequest)
  {
    ArgumentNullException.ThrowIfNull(attestationVerifyOutcome);

    string shortTree = ShortSha(attestationVerifyOutcome.Tree);

    return attestationVerifyOutcome.AttestationVerificationStatus switch
    {
      AttestationVerificationStatus.Valid =>
        $"Attestation valid: check_set {ShortSha(attestationVerifyOutcome.CheckSet)} ts {attestationVerifyOutcome.Ts}",

      AttestationVerificationStatus.NoNote or AttestationVerificationStatus.RefMissing =>
        isPullRequest
          ? $"tree {shortTree} is unattested"
          : $"tree {shortTree} is unattested — pull master locally so ganda can attest (ganda repo attest)",

      AttestationVerificationStatus.FetchFailed =>
        $"Could not fetch attestation notes for tree {shortTree} ({attestationVerifyOutcome.Detail}) — try again",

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
