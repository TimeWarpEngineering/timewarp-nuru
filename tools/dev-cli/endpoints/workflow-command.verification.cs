#region Purpose
// Workflow handler: step bookkeeping, package verification, attestation policy step, and repo helpers.
#endregion

#region Design
// The package layout gate verifies that the critical payload is inside the nupkgs this run
// uploads, because they are the exact bytes a future release promotes. Pack can silently produce
// hollow packages and tests never look inside a nupkg. Layout and Release-configuration gates
// return false and set the exit code when the built packages must not ship. The Release-configuration
// gate exists because published betas up to beta.80 shipped Debug assemblies after
// later steps repacked over the Release package.
// Attestation policy is shared by PR/merge and release. Precedence: CLI --attestation (is not
// null, so an empty value still overrides), then config attestation.mode, then the context default
// (DefaultPrAttestationMode or DefaultReleaseAttestationMode). Mode interpretation is pure in
// AttestationConfigResolver; the method only applies it. Off skips verify. Require verifies and
// aborts on non-Valid. Warn verifies and shows an advisory without aborting, with RepeatAdvisory
// set so PR can re-print before SUCCEEDED. Unrecognized non-blank raw values surface a typo
// warning then EffectiveMode(whenUnset), never silently Off.
// Repo root heuristic shared by both pipeline modes: prefer the AOT-published binary on-disk
// layout (bin/<rid>/, so the repo root is four levels up), and fall back to the current directory
// when that guess misses, for example under dotnet run tools/dev-cli/dev.cs.
#endregion

namespace DevCli;

public sealed partial class WorkflowCommand
{
  internal sealed partial class Handler
  {
    private string BeginStep(int stepNumber, List<string> stepNames)
    {
      string label = $"Step {stepNumber}/{stepNames.Count}";
      if (stepNumber > 1)
      {
        Terminal.WriteLine("");
      }

      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine($"  {label}: {stepNames[stepNumber - 1]}");
      Terminal.WriteLine("===============================================================================");
      return label;
    }

    private bool VerifyBuiltPackages()
    {
      string layoutRepoRoot = ResolveRepoRoot();
      string? layoutVersion = ReadPropsVersion(layoutRepoRoot);
      if (string.IsNullOrWhiteSpace(layoutVersion))
      {
        Terminal.WriteErrorLine("Package layout gate failed: could not read package version from directory.build.props — cannot locate the TimeWarp.Nuru nupkg to verify.");
        Environment.ExitCode = 1;
        return false;
      }

      string nuruNupkg = Path.Combine(layoutRepoRoot, "artifacts", "packages", $"TimeWarp.Nuru.{layoutVersion}.nupkg");
      if (!File.Exists(nuruNupkg))
      {
        Terminal.WriteErrorLine($"Package layout gate failed: expected {nuruNupkg} to exist after build (GeneratePackageOnBuild).");
        Environment.ExitCode = 1;
        return false;
      }

      IReadOnlyList<string> missing = NupkgLayoutCheck.FindMissing(nuruNupkg, NupkgLayoutCheck.NuruRequiredPackageEntries);
      if (missing.Count > 0)
      {
        Terminal.WriteErrorLine($"Package layout gate failed: TimeWarp.Nuru.{layoutVersion}.nupkg is missing required entries: {string.Join(", ", missing)}. Pack produced a hollow package (kanban 461 class) — do not ship this artifact.");
        Environment.ExitCode = 1;
        return false;
      }

      Terminal.WriteLine($"Package layout verified: TimeWarp.Nuru.{layoutVersion}.nupkg contains all {NupkgLayoutCheck.NuruRequiredPackageEntries.Length} required payload entries.");

      AssemblyBuildInfo packedAssemblyBuildInfo = NupkgLayoutCheck.ReadPackedAssemblyBuildInfo(nuruNupkg, "lib/net11.0/TimeWarp.Nuru.dll");
      if (!string.Equals(packedAssemblyBuildInfo.Configuration, "Release", StringComparison.Ordinal) || !packedAssemblyBuildInfo.IsOptimized)
      {
        Terminal.WriteErrorLine($"Package layout gate failed: TimeWarp.Nuru.{layoutVersion}.nupkg lib/net11.0/TimeWarp.Nuru.dll is not a Release build (Configuration='{packedAssemblyBuildInfo.Configuration}', Debuggable flags=0x{packedAssemblyBuildInfo.DebuggableFlags:X}). Do not ship this artifact.");
        Environment.ExitCode = 1;
        return false;
      }

      Terminal.WriteLine("Package configuration verified: lib/net11.0/TimeWarp.Nuru.dll is a Release, optimized build.");
      return true;
    }

    private bool VerifyPackagesUnchanged(string packagesDir, Dictionary<string, string> packageHashes)
    {
      Dictionary<string, string> finalHashes = HashPackages(packagesDir);
      List<string> changedPackages = [];
      foreach ((string packageName, string packageHash) in packageHashes)
      {
        if (!finalHashes.TryGetValue(packageName, out string? finalHash))
        {
          changedPackages.Add($"{packageName} (disappeared)");
        }
        else if (!string.Equals(packageHash, finalHash, StringComparison.Ordinal))
        {
          changedPackages.Add($"{packageName} (changed)");
        }
      }

      foreach (string packageName in finalHashes.Keys)
      {
        if (!packageHashes.ContainsKey(packageName))
        {
          changedPackages.Add($"{packageName} (appeared)");
        }
      }

      if (changedPackages.Count > 0)
      {
        Terminal.WriteErrorLine($"Package integrity gate failed: the samples/tests steps rebuilt or repacked a package after the verified build: {string.Join(", ", changedPackages.Order(StringComparer.Ordinal))}. The artifact must not ship.");
        Environment.ExitCode = 1;
        return false;
      }

      Terminal.WriteLine($"Package integrity verified: {packageHashes.Count} packages unchanged since build.");
      return true;
    }

    private async Task<AttestationStepResult> RunAttestationPolicyStepAsync(
      string repoRoot,
      string? cliAttestationMode,
      AttestationMode whenUnsetAttestationMode)
    {
      RepoConfig repoConfig = await ConfigServiceRepoConfigService.GetConfigAsync(CancellationToken.None).ConfigureAwait(false);
      string? rawMode = cliAttestationMode is not null
        ? cliAttestationMode
        : repoConfig.AttestationConfig?.Mode;
      AttestationModeResolution attestationModeResolution = AttestationConfigResolver.ResolveMode(rawMode);
      AttestationMode attestationMode = AttestationConfigResolver.EffectiveMode(attestationModeResolution, whenUnsetAttestationMode);

      if (attestationModeResolution.UnrecognizedValue is not null)
      {
        string defaultLabel = whenUnsetAttestationMode.ToString().ToLowerInvariant();
        Terminal.WriteLine($"Warning: unrecognized attestation.mode '{attestationModeResolution.UnrecognizedValue}' — treating as '{defaultLabel}'. Valid values: off, warn, require.".Yellow());
      }

      if (attestationMode == AttestationMode.Off)
      {
        Terminal.WriteLine("Attestation skipped (mode=off).");
        return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: null);
      }

      AttestationVerifyOutcome attestationVerifyOutcome = await AttestationVerifyRunner.VerifyAsync(repoRoot, "HEAD").ConfigureAwait(false);

      if (attestationVerifyOutcome.AttestationVerificationStatus == AttestationVerificationStatus.Valid)
      {
        Terminal.WriteLine($"Attestation valid: check_set {ShortSha(attestationVerifyOutcome.CheckSet)} ts {attestationVerifyOutcome.Ts}");
        return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: null);
      }

      string message = AttestationVerifyRunner.Describe(attestationVerifyOutcome);

      if (attestationMode == AttestationMode.Require)
      {
        Terminal.WriteErrorLine($"Attestation required (mode=require): {message}");
        return new AttestationStepResult(ShouldAbort: true, RepeatAdvisory: null);
      }

      string advisory = $"Attestation advisory (mode=warn, not enforced): {message}";
      Terminal.WriteLine("");
      Terminal.WriteLine("*******************************************************************************".Yellow());
      Terminal.WriteLine($"  {advisory}".Yellow());
      Terminal.WriteLine("  Set attestation.mode = \"require\" in .timewarp/dev.jsonc (or pass".Yellow());
      Terminal.WriteLine("  --attestation require) to enforce this in CI (kanban task 458-011).".Yellow());
      Terminal.WriteLine("*******************************************************************************".Yellow());

      return new AttestationStepResult(ShouldAbort: false, RepeatAdvisory: advisory);
    }

    private static Dictionary<string, string> HashPackages(string packagesDir)
    {
      Dictionary<string, string> hashes = [with(StringComparer.Ordinal)];
      if (!Directory.Exists(packagesDir))
      {
        return hashes;
      }

      foreach (string file in Directory.EnumerateFiles(packagesDir, "*.nupkg"))
      {
        using FileStream fileStream = File.OpenRead(file);
        hashes[Path.GetFileName(file)] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fileStream));
      }

      return hashes;
    }

    private void AbortPipeline(string reason)
    {
      Terminal.WriteLine("");
      Terminal.WriteLine("===============================================================================");
      Terminal.WriteLine($"  Pipeline ABORTED — {reason}");
      Terminal.WriteLine("===============================================================================");
      Environment.ExitCode = 1;
    }

    private static string ResolveRepoRoot()
    {
      string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
      if (!File.Exists(Path.Combine(repoRoot, "timewarp-nuru.slnx")))
      {
        repoRoot = Path.GetFullPath(Directory.GetCurrentDirectory());
      }

      return repoRoot;
    }
  }
}
