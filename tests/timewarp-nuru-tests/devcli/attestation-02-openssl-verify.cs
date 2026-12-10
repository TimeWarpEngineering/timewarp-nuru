#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the openssl verify loop end to end using a throwaway Ed25519 keypair generated in the test (task
// 458-010).
#endregion

#region Design
// - Must never read, copy, or sign with anything under ~/.timewarp/ganda/keys/; that is the production trust root.
//   The throwaway Ed25519 public key is injected through AttestationVerifier.Evaluate's keyOverride seam, never via
//   AttestationVerifier.KnownKeys.
// - Reproduces the exact command AttestationVerifyRunner.VerifyAsync runs against a real note:
//   `openssl pkeyutl -verify -pubin -inkey <pem> -rawin -in <payload> -sigfile <sig>`, using the evaluation's own derived
//   bytes and PEM, so the PEM that reaches openssl in production is what is tested.
// - SPKI DER for Ed25519 is a fixed 12-byte prefix plus the 32-byte raw key (RFC 8410), matching BuildPublicKeyPem.
// - Flipping one signature byte must make verification fail with a nonzero exit.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class AttestationOpenSslVerifyTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AttestationOpenSslVerifyTests>();

  private const string FakeTree = "b2eea2c9acdd5f1a0cd3f1a07af36ed1658409b1";
  private const string FakeCheckSet = "deadbeefcafef00ddeadbeefcafef00ddeadbeefcafef00ddeadbeefcafef00d";
  private const string FakeTs = "2026-08-08T12:00:00Z";
  private const string ThrowawayKeyId = "tw-test-1";

  public static async Task Full_loop_generates_signs_evaluates_and_verifies_with_a_throwaway_key()
  {
    DirectoryInfo workDirectoryInfo = Directory.CreateTempSubdirectory("attest-openssl-test-");
    try
    {
      string privPemPath = Path.Combine(workDirectoryInfo.FullName, "throwaway-priv.pem");
      string pubDerPath = Path.Combine(workDirectoryInfo.FullName, "throwaway-pub.der");

      CommandOutput genResultCommandOutput = await Shell.Builder("openssl")
        .WithArguments("genpkey", "-algorithm", "ed25519", "-out", privPemPath)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);
      genResultCommandOutput.ExitCode.ShouldBe(0, genResultCommandOutput.Stderr);

      CommandOutput pubDerResultCommandOutput = await Shell.Builder("openssl")
        .WithArguments("pkey", "-in", privPemPath, "-pubout", "-outform", "DER", "-out", pubDerPath)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);
      pubDerResultCommandOutput.ExitCode.ShouldBe(0, pubDerResultCommandOutput.Stderr);

      byte[] pubDer = await File.ReadAllBytesAsync(pubDerPath);
      pubDer.Length.ShouldBe(44);
      byte[] throwawayRawKey = pubDer[^32..];
      string throwawayHex = Convert.ToHexString(throwawayRawKey).ToLowerInvariant();

      Dictionary<string, string> keyOverride = new(StringComparer.Ordinal) { [ThrowawayKeyId] = throwawayHex };

      byte[] canonicalBytes = AttestationVerifier.BuildCanonicalBytes(FakeTree, FakeCheckSet, FakeTs, ThrowawayKeyId);
      string payloadPath = Path.Combine(workDirectoryInfo.FullName, "payload.bin");
      await File.WriteAllBytesAsync(payloadPath, canonicalBytes);

      string sigPath = Path.Combine(workDirectoryInfo.FullName, "sig.bin");
      CommandOutput signResultCommandOutput = await Shell.Builder("openssl")
        .WithArguments("pkeyutl", "-sign", "-inkey", privPemPath, "-rawin", "-in", payloadPath, "-out", sigPath)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);
      signResultCommandOutput.ExitCode.ShouldBe(0, signResultCommandOutput.Stderr);

      byte[] sigBytes = await File.ReadAllBytesAsync(sigPath);
      sigBytes.Length.ShouldBe(64);
      string sigBase64Url = Convert.ToBase64String(sigBytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

      string noteJson =
        $$"""{"v":1,"alg":"ed25519","tree":"{{FakeTree}}","check_set":"{{FakeCheckSet}}","ts":"{{FakeTs}}","key_id":"{{ThrowawayKeyId}}","sig":"{{sigBase64Url}}"}""";

      AttestationEvaluation attestationEvaluation = AttestationVerifier.Evaluate(noteJson, FakeTree, keyOverride);

      attestationEvaluation.AttestationVerificationStatus.ShouldBe(AttestationVerificationStatus.ReadyToVerify);
      attestationEvaluation.CanonicalBytes.ShouldNotBeNull();
      attestationEvaluation.SignatureBytes.ShouldNotBeNull();
      attestationEvaluation.PublicKeyPem.ShouldNotBeNull();
      attestationEvaluation.CanonicalBytes.ShouldBe(canonicalBytes);
      attestationEvaluation.SignatureBytes.ShouldBe(sigBytes);

      string derivedPayloadPath = Path.Combine(workDirectoryInfo.FullName, "derived-payload.bin");
      string derivedSigPath = Path.Combine(workDirectoryInfo.FullName, "derived-sig.bin");
      string derivedPemPath = Path.Combine(workDirectoryInfo.FullName, "derived-pub.pem");

      await File.WriteAllBytesAsync(derivedPayloadPath, attestationEvaluation.CanonicalBytes!);
      await File.WriteAllBytesAsync(derivedSigPath, attestationEvaluation.SignatureBytes!);
      await File.WriteAllTextAsync(derivedPemPath, attestationEvaluation.PublicKeyPem);

      CommandOutput verifyResultCommandOutput = await Shell.Builder("openssl")
        .WithArguments("pkeyutl", "-verify", "-pubin", "-inkey", derivedPemPath, "-rawin", "-in", derivedPayloadPath, "-sigfile", derivedSigPath)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);

      verifyResultCommandOutput.ExitCode.ShouldBe(0, verifyResultCommandOutput.Stderr);

      byte[] tamperedSig = (byte[])attestationEvaluation.SignatureBytes!.Clone();
      tamperedSig[0] ^= 0xFF;
      string tamperedSigPath = Path.Combine(workDirectoryInfo.FullName, "tampered-sig.bin");
      await File.WriteAllBytesAsync(tamperedSigPath, tamperedSig);

      CommandOutput tamperedVerifyResultCommandOutput = await Shell.Builder("openssl")
        .WithArguments("pkeyutl", "-verify", "-pubin", "-inkey", derivedPemPath, "-rawin", "-in", derivedPayloadPath, "-sigfile", tamperedSigPath)
        .WithNoValidation()
        .CaptureAsync(CancellationToken.None);

      tamperedVerifyResultCommandOutput.ExitCode.ShouldNotBe(0);
    }
    finally
    {
      workDirectoryInfo.Delete(recursive: true);
    }
  }
}

}
