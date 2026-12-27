#region Purpose
// Verify that the version in Directory.Build.props is neither already released nor behind the latest published version.
#endregion
#region Design
// CheckVersionService compares order and membership in the published NuGet versions
// (NuGetVersionService, HttpClient-based — no NuGet.Protocol dependency).
// The props version comes from the shared PropsVersionReader (trimmed, same
// reader as release-command) and a NuGet lookup that fails for any reason
// other than 404 aborts the gate with exit code 1 rather than being counted
// as "not published": it fails closed, so a 429, 5xx or network failure never reads as safe to
// release.
// Package set precedence: --package overrides everything
// for a single ad-hoc run; else dev.jsonc's checkVersionConfig.packages (DevCliConfigLocator)
// (an explicit, repo-level override); else the derived set of packable projects
// under source/ (IPackableProjectService, IsPackable=true via MSBuild evaluation)
// — so a repo with no override needs zero hand-maintained package lists. A
// --package value that parses to zero packages (e.g. ",") is still an explicit
// override and does NOT fall through to derivation — it hits the same "no
// packages" error as an empty/unconfigured repo.
//
// After the two version lines, PrereleaseDistance reports how many prerelease
// increments separate source from the latest published version when that gap
// is honest (same core, same label, only the number differs). A gap greater
// than 1 warns that intermediate numbers were bumped and never published, and
// exits 0 — a deliberate jump is legitimate. --strict turns that warning into
// exit code 1 for CI. Every other shape (core change, different label, no
// published version) keeps the two version lines and omits the distance.
//
// Declared feeds: each package is read from the feeds
// the repo publishes to, checkVersionConfig.feeds resolved by
// PackageFeedsResolver (default nuget.org; `dev release` uses the same
// resolver), through NuGetVersionService.LookupAsync. A version on any
// declared feed is published, and "Latest NuGet version" is the highest
// version on any of them. An invalid feeds value fails before any lookup. A
// version on no declared feed while a declared GitHub Packages feed could not
// be read refuses with its own message (feed, HTTP status, fix), never
// "already released". The result carries the cause to the release job.
//
// --package values become URL path segments, so every id is validated against the NuGet id grammar
// before any HTTP call. When the package set comes from checkVersionConfig.packages, the handler
// prints a nudge to delete it and derive from IsPackable; --package gets no nudge because it is an
// intentional single-run override. A partial publish (some packages already at the version) warns
// and exits 0: the run resumes the push, which is safe only for the same commit, and the release
// gate's tag-pin check enforces that. SourceVersion is a test seam, not a CLI option: when set it
// replaces the version read from source/Directory.Build.props.
// Feed membership cannot confirm symbol uploads. Only the release pipeline sets
// the symbol retry flag, after verifying that the version tag points to HEAD.
#endregion

namespace DevCli;

[NuruRoute("check-version", Description = "Verify version is ready to release")]
[NuruRouteExample("check-version --strict", Description = "Fail when source is more than one prerelease increment ahead of the latest published version")]
internal sealed class CheckVersionCommand : ICommand<Unit>
{
  [Option("package", Description = "NuGet package ID to check (comma-separated)")]
  public string? Package { get; set; }

  [Option("strict", Description = "Exit non-zero when source is more than one prerelease increment ahead of the latest published version")]
  public bool Strict { get; set; }

  public string? SourceVersion { get; set; }

  internal sealed class Handler : IRequestHandler<CheckVersionCommand, Unit>
  {
    private readonly ITerminal Terminal;
    private readonly NuGetVersionService NuGetVersionService;
    private readonly IRepoConfigService RepoConfigService;
    private readonly IPackableProjectService PackableProjectService;

    public Handler
    (
      ITerminal terminal,
      NuGetVersionService nuGetVersionService,
      IRepoConfigService repoConfigService,
      IPackableProjectService packableProjectService
    )
    {
      Terminal = terminal;
      NuGetVersionService = nuGetVersionService;
      RepoConfigService = repoConfigService;
      PackableProjectService = packableProjectService;
    }

    public async ValueTask<Unit> Handle(CheckVersionCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);

      string? repoRoot = Git.FindRoot();
      RepoConfig repoConfig = await RepoConfigService.GetConfigAsync(cancellationToken).ConfigureAwait(false);
      CheckVersionConfig? checkVersionConfig = repoConfig.CheckVersionConfig;
      CheckVersionService checkVersionService = new(NuGetVersionService, PackableProjectService);
      CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(
        repoRoot, command.SourceVersion ?? PropsVersionReader.Read(repoRoot), command.Package ?? checkVersionConfig?.Packages,
        PackageFeedsResolver.Resolve(checkVersionConfig?.Feeds), cancellationToken).ConfigureAwait(false);

      if (command.Package is null && checkVersionConfig?.Packages is not null && checkVersionResult.Packages.Count > 0)
      {
        Terminal.WriteLine("Using configured package override; delete checkVersionConfig.packages to derive the set from IsPackable.");
      }

      CheckVersionReport.Write(Terminal, checkVersionResult);
      bool accepted = checkVersionResult.CheckVersionOutcome switch
      {
        CheckVersionOutcome.NewVersion or CheckVersionOutcome.PartiallyPublished => true,
        _ => false
      };
      if (!accepted || (command.Strict && PrereleaseDistance.IsStrictFailure(PrereleaseDistance.TryGetIncrements(checkVersionResult.Version!, checkVersionResult.Latest))))
      {
        Environment.ExitCode = 1;
      }

      return Unit.Value;
    }
  }
}

internal static class CheckVersionReport
{
  public static void Write(ITerminal terminal, CheckVersionResult checkVersionResult, bool retrySymbols = false)
  {
    string? latestNuGetVersion = checkVersionResult.Latest;
    if (checkVersionResult.Version is string version)
    {
      terminal.WriteLine($"Version in source: {checkVersionResult.Version}".Cyan());
      string latestDisplay = latestNuGetVersion ?? "(none)";
      terminal.WriteLine($"Latest NuGet version: {latestDisplay}".Cyan());

      int? prereleaseIncrements = PrereleaseDistance.TryGetIncrements(version, latestNuGetVersion);
      if (prereleaseIncrements is int increments && latestNuGetVersion is not null)
      {
        terminal.WriteLine(PrereleaseDistance.FormatDistanceLine(increments, latestNuGetVersion));
        string? skippedReleaseWarning = PrereleaseDistance.FormatSkippedReleaseWarning(increments);
        if (skippedReleaseWarning is not null)
        {
          terminal.WriteLine(skippedReleaseWarning.Yellow());
        }
      }

      terminal.WriteLine($"Packages checked: {string.Join(", ", checkVersionResult.Packages)}");
      terminal.WriteLine("");
    }

    switch (checkVersionResult.CheckVersionOutcome)
    {
      case CheckVersionOutcome.NewVersion:
        terminal.WriteLine("✓ Version in source is new — safe to release.".Green());
        break;

      case CheckVersionOutcome.PartiallyPublished:
        List<string> missingPackages = [.. checkVersionResult.Packages.Except(checkVersionResult.Published)];
        terminal.WriteLine($"Partial publish detected: {checkVersionResult.Published.Count} of {checkVersionResult.Packages.Count} packages already have {checkVersionResult.Version}.".Yellow());
        terminal.WriteLine($"  Already published: {string.Join(", ", checkVersionResult.Published)}".Yellow());
        terminal.WriteLine($"  Missing: {string.Join(", ", missingPackages)}".Yellow());
        terminal.WriteLine("  This run will resume the push (--skip-duplicate no-ops the already-published packages).".Yellow());
        terminal.WriteLine("  Safe only if this is the SAME commit as the earlier partial push — the release gate's tag-pin check enforces that. Bump the version instead if the source has changed.".Yellow());
        break;

      case CheckVersionOutcome.AlreadyReleased:
        if (retrySymbols)
        {
          terminal.WriteLine($"All packages for {checkVersionResult.Version} are published. Retrying the tagged release to push any missing symbols (--skip-duplicate).");
          break;
        }

        terminal.WriteLine($"✗ Version {checkVersionResult.Version} was already released.".Red());
        terminal.WriteLine("  Bump the version before releasing.".Yellow());
        terminal.WriteLine($"  Already published: {string.Join(", ", checkVersionResult.Published)}".Yellow());
        break;

      default:
        terminal.WriteErrorLine($"Error: {checkVersionResult.Error}");
        break;
    }
  }
}
