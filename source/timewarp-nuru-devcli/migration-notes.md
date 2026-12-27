# Migration notes

Part of [TimeWarp.Nuru.DevCli](readme.md). Newest release first.

## Next release after 4.0.0-beta.31

Callers of `AttestationVerifyRunner.Describe` must now pass `isPullRequest` (for example, `isPullRequest: ciMode == CiMode.Pr`).

After upgrading, you can remove `.github/actions` from `pullRequestBuild.buildPaths` in `dev.jsonc`.
Changes under that directory always trigger a pull request build, even if `nonBuildPaths` includes `.github/**`.

DevCli now declares dependencies on `TimeWarp.Nuru`, `TimeWarp.Terminal`, `TimeWarp.Mediator`, `TimeWarp.Amuru`
and `TimeWarp.Amuru.Tools`. Older direct pins fail restore with `NU1605`. Match `TimeWarp.Nuru` to DevCli's
version. Raise direct pins for `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` to at least 3.0.0-beta.19
and `TimeWarp.Terminal` to at least 2.0.0-beta.11. If you pin `TimeWarp.Mediator`, use at least the version DevCli requires.

[Custom release pipelines](custom-release-pipelines.md) must replace `CheckVersionAbort` and the removed
handler properties `LastCheckVersionOutcome` and `GitHubPackageFeedUnreadableException`.
Call `CheckVersionService.CheckAsync`, switch on `CheckVersionOutcome` and use `result.AbortReason` on refusal.
`Behind` fails even on a tagged retry when a declared feed has a higher version.

To replace a local release pipeline, add `<Compile Include="$(NuruDevCliContentDirectory)release/*.cs" />`
after importing the dev CLI package props.

In the release workflow handler, pass the existing services and repository settings.

```csharp
ReleasePipeline pipeline = new(terminal, nuGetVersionService, repoConfigService,
  packableProjectService, feed: packageSource, notifyAsync: NotifySiteAsync);
await pipeline.RunAsync(repoRoot, apiKey, cliAttestationMode);
```

Include `.snupkg` files in the CI `Packages-*` artifact. To retry missing symbols, rerun at the tagged commit.
Each file pushes separately with `--skip-duplicate`. Untagged runs and standalone `dev check-version` still
refuse a published version.

Omit `feed` for NuGet.org. The optional callback takes `(IReadOnlyList<PackableProject> projects, string
version)` and returns a Task. It runs once after all pushes succeed. An exception fails the push stage. The
shared pipeline checks downloaded assemblies for Debug or unoptimized builds.

Before enabling this check, build your packages in Release with optimizations enabled and upgrade any bundled
Debug dependencies, including analyzers. Otherwise the check will refuse your next release.

If you maintain your own release pipeline, updating DevCli alone leaves the check inactive. After
`CiRunPromotion.VerifyPackageSet` succeeds, call `NupkgLayoutCheck.FindDebugAssemblies` with the downloaded
`.nupkg` paths. Print each returned failure and stop before pushing if the list is nonempty.

`NupkgLayoutCheck.ReadAssemblyBuildInfo` can now return `null` for a native DLL. Check for `null` before
reading managed build attributes.

## Next release after 4.0.0-beta.26: content compiles under TimeWarp.SourceGenerators 1.0.0-beta.23 (kanban task 637)

TimeWarp.SourceGenerators 1.0.0-beta.23 applies TWA0023 (type-stem identifiers) to lambda
parameters. 4.0.0-beta.26 raised 26 of them in eight content files, which fails a consumer
that builds with warnings as errors. The lambda parameters now end with their type name. Only
lambda parameters changed, so no public member, parameter name, or behavior changes and a repo
has nothing to update.

## Next release after 4.0.0-beta.25: `.tools/timewarp/dev-cli/dev.jsonc` discovery (kanban task 632)

DevCli reads `.tools/timewarp/dev-cli/dev.jsonc` first, then the pilot `.tools/devcli/dev.jsonc`,
then the legacy `.timewarp/dev.jsonc`. A repo that changes nothing keeps working. See
[Configuration file location](dev-config.md) for precedence, the warning, and the staged
migration.

- `DevCliConfigSource.Tools` is now `DevCliConfigSource.Pilot`, and a new `Vendor` value comes
  first. `DevCliConfigLocator.ToolsConfigRelativePath` is now `PilotConfigRelativePath`, beside the
  new `VendorConfigRelativePath`; `DevCliConfigLocator.Candidates` lists all three in order. These
  are internal, so only code compiled with the DevCli content that names them changes.
- The differing-copies warning names every copy that differs from the selected one, not only the
  legacy file.

## Next release after 4.0.0-beta.24: `.tools/devcli/dev.jsonc` discovery (kanban task 630-002)

DevCli reads `.tools/devcli/dev.jsonc` first and falls back to `.timewarp/dev.jsonc`. A repo
that changes nothing keeps working. `DevCliConfigLocator` is the one rule, shared by
`RepoConfigService` and `PullRequestBuildClassifier`; see
[Configuration file location](dev-config.md) for precedence, the
both-files warning, and the staged migration.

- `RepoConfigService` now takes an `ITerminal` (for the warning when both files exist and
  differ). Repos that register it with `services.AddSingleton<IRepoConfigService,
  RepoConfigService>()` need no change; code that calls `new RepoConfigService()` passes a
  terminal.
- `PullRequestBuildClassifier.DecideAsync(repoRoot, cancellationToken)` accepts a directory
  inside the repository or a linked worktree and resolves the root. The new
  `DecideFromRepositoryAsync(startPath, eventName, eventPath, cancellationToken)` is the same
  call with the event inputs passed in.
- An invalid `pullRequestBuild` entry's message now begins `dev.jsonc pullRequestBuild entry`
  instead of `.timewarp/dev.jsonc pullRequestBuild entry`, and an unreadable config names the
  file that was selected.

## Next release after 4.0.0-beta.19: content compiles under TimeWarp.SourceGenerators 1.0.0-beta.21

The shipped files raise no TWA0023 (type-stem identifiers) and no TW0007 (file-level usings)
under TimeWarp.SourceGenerators 1.0.0-beta.21. Identifiers now end with their type name, so a
repo that calls DevCli members by the old names updates them. The ones a repo is most likely
to touch:

- `IDevAuditCheck.RunAsync`, `IDevAuditPassCache` methods, and `DevAuditRunner.RunAsync`: the
  `context` parameter is `devAuditContext`; `passCache` is `devAuditPassCache`. The partial
  `DevAuditChecks.ConfigurePassCache` declares `devAuditPassCache`, so a repo's implementing
  part uses that name.
- `IDevBenchmark.PrepareAsync`: the `tree` parameter is `devBenchmarkTree`.
- `BenchmarkComparison.Base`/`Head`/`Verdict` are `BaseBenchmarkSideStatistics`,
  `HeadBenchmarkSideStatistics`, `ComparisonBenchmarkVerdict`. `DevBenchmarkResult.Base`/
  `Head`/`Comparison` are `BaseDevBenchmarkRevision`, `HeadDevBenchmarkRevision`,
  `ResultBenchmarkComparison`. The JSON output is unchanged.
- `AttestationConfigResolver.DefaultPrMode`/`DefaultReleaseMode` are
  `DefaultPrAttestationMode`/`DefaultReleaseAttestationMode`. `AttestationVerifyOutcome.Status`
  and `AttestationEvaluation.Status` are `AttestationVerificationStatus`.
- `RepoConfig.Attestation`/`PullRequestBuild` are `AttestationConfig`/`PullRequestBuildConfig`.
  The `.timewarp/dev.jsonc` keys are unchanged.
- `PackageFeedLookup.Feeds`/`GitHubPackagesFailure` are `PackageFeeds`/
  `GitHubPackageFeedUnreadableException`.
- `PackageFeedsResolution.Feeds` is `ResolvedPackageFeeds`, and
  `PackageFeedsResolver.DefaultFeeds` is `DefaultPackageFeeds`.
- `CheckVersionCommand.Handler.Outcome`/`GitHubPackagesFailure` are
  `LastCheckVersionOutcome`/`GitHubPackageFeedUnreadableException`.
- `PackagesArtifactOutcome.Status`/`Artifact` are `PackagesArtifactStatus`/`RunArtifact`.
- `ReleaseAttestationGuardVerdict.Kind` is `ReleaseAttestationGuardKind`.

The consumer must also supply the global usings listed under [Requirements](readme.md#requirements).

## 4.0.0-beta.17+: shared `dev benchmark` contract (kanban task 578)

DevCli now owns `benchmark list` and `benchmark run`. A dev CLI with its own
`[NuruRoute("benchmark")]` endpoint keeps compiling (the routes differ), but a perf sweep only
reads the shared contract: register named benchmarks in `DevBenchmarks.AddRepoBenchmarks`
(see [Benchmark contract](readme.md#benchmark-contract-dev-benchmark)) and retire stored absolute
baselines.

## 4.0.0-beta.18+: `dev audit` options, pass cache and subset run (kanban task 601)

`IDevAuditCheck.RunAsync` takes a `DevAuditContext` first:
`RunAsync(DevAuditContext devAuditContext, CancellationToken cancellationToken)`. Add the
parameter to each check; read `devAuditContext.RepoRoot`, `devAuditContext.Verbose` and
`devAuditContext.Force` where a check needs them. `DevAuditRunner.RunAsync` takes the context and a pass cache:
`RunAsync(checks, devAuditContext, terminal, devAuditPassCache, cancellationToken)`.

A dev CLI with its own `audit` command for `--force`, `--verbose` or a pass stamp can drop it:
the shared route has both options, `ConfigurePassCache` with `DevAuditTreeStamp.Create()`
replaces a tree stamp like ganda's `DevAuditStamp` (same key rule and file path), and
`DevAuditChecks.Named(...)` replaces a scoped in-process run (see
[Repo audit checks](dev-audit.md)).

## 4.0.0-beta.17+: shared `dev audit` endpoint (`audit-command.cs`, kanban task 600)

DevCli now owns the `audit` route. A dev CLI that defines its own `[NuruRoute("audit")]`
endpoint gets a route clash after this upgrade. Delete that endpoint, move each check it ran
into an `IDevAuditCheck`, and add them in `DevAuditChecks.AddRepoChecks` (see
[Repo audit checks](dev-audit.md)).

## 4.0.0-beta.16+: typed Amuru builders (kanban task 598)

TimeWarp.Amuru 3.0.0-beta.9 adds AMURU0001, a compile error for a raw `Shell.Builder("gh")` or
`Shell.Builder("dotnet")` call that has a typed builder. The content now calls `Gh.Auth()`,
`Gh.Run().List()`, `Gh.Api()` and `Gh.Release().Create()`, so a consumer dev CLI builds against
Amuru beta.9. `ReleaseGuard.BuildReleaseCreateArguments` is replaced by
`ReleaseGuard.BuildReleaseCreate(tag, version)`, which returns the `GhReleaseCreateBuilder`; its
`ToArguments()` gives the printed command (`--prerelease` now comes before `--verify-tag`).
The packable-project scan keeps `dotnet msbuild … -nodeReuse:false` on `DotNet.Builder()`
until `DotNet.MsBuild()` has a node-reuse option (timewarp-amuru task 154).

Bump `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` to 3.0.0-beta.9 or later with this release.

## 4.0.0-beta.15+: shared pull request build decision (`pull-request-build-classifier.cs`, kanban task 595)

`PullRequestBuildClassifier` replaces the hand copies of the non-build path rule (ganda's
`WorkflowChangeFilter`, the factory template's `NonBuildPaths`, and per-repo copies).

**To adopt:**

- Delete the repo's own copy of the rule and call
  `PullRequestBuildClassifier.DecideAsync(repoRoot, cancellationToken)` from the `workflow` command (see
  [The one call](readme.md#the-one-call)). A local type named `PullRequestBuildClassifier`,
  `PullRequestBuildDecision`, or `PullRequestBuildConfig` in namespace `DevCli` fails the build
  with `CS0101`.
- Remove `paths` / `paths-ignore` from the `pull_request` trigger in `workflow.yml`.
- Move repo-specific additions to `pullRequestBuild` in `.timewarp/dev.jsonc`.

## Next release after 4.0.0-beta.10: publish gates read only the declared feeds (kanban task 564)

4.0.0-beta.8 through 4.0.0-beta.10 read nuget.org and GitHub Packages for every repo, so a
nuget.org-only repo needed a GitHub token with `read:packages` to release. The gates now read the
feeds named in `checkVersionConfig.feeds`, and the default is `nuget.org`.

**To adopt:**

- A repo that publishes to GitHub Packages adds `"feeds": "nuget.org,github-packages"` (or
  `"github-packages"` when nothing goes to nuget.org) under `checkVersionConfig`. Without it the
  gates stop seeing its GitHub Packages versions.
- A nuget.org-only repo needs no change, and can drop `packages: read` from jobs that held it
  only for the gate.
- A forked caller of `NuGetVersionService.LookupAsync(packageId, cancellationToken)` passes the resolved feed
  set: `LookupAsync(packageId, PackageFeedsResolver.Resolve(repoConfig.CheckVersionConfig?.Feeds).ResolvedPackageFeeds, cancellationToken)`,
  after reporting a non-null `Error`. `PackageFeedLookup`'s constructor takes the feed set as its
  second argument.

## 4.0.0-beta.10+: every DevCli type is `internal` (kanban task 560)

Every type in the content, top-level and nested, is `internal`. The files compile into your
`tools/dev-cli` assembly, so your code still uses them, and the package no longer raises CA1034
(nested public `Handler`) or CA2000 (`NuGetVersionService`) in your build.

- A public type of yours that exposes a DevCli type in a public signature now fails with CS0051
  or CS0053. The usual case is a public `WorkflowCommand.Handler` whose constructor takes
  `NuGetVersionService`, `IRepoConfigService` or `IPackableProjectService`. Make that type
  `internal`.
- Take TimeWarp.Nuru at the same version. Its source-generated DI now constructs internal
  services declared in your assembly; an older Nuru reports NURU054 for the DevCli services.
- Once you take this version, drop `CA1034` and `CA2000` from `tools/dev-cli` `NoWarn` if they
  were there only for package content.

## 4.0.0-beta.8+: publish gates read nuget.org and GitHub Packages (`package-feed-lookup.cs`)

`check-version` and `dev release` used to ask only nuget.org. A package on the org GitHub
Packages feed (`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`) always looked
unpublished, so the gates let a version be released twice. Both gates now read both feeds and
count a version on either as published. (Superseded by the next release after
4.0.0-beta.10: the gates read only the feeds in `checkVersionConfig.feeds`, default nuget.org.)

GitHub Packages needs a token with `read:packages` (`GITHUB_TOKEN`, then `GH_TOKEN`, then
`gh auth token`). When a version is not on nuget.org and GitHub Packages cannot be read (no
token, 401, 403, unreachable), the gates refuse with a message that names the feed, the HTTP
status and the fix. A 404 from GitHub Packages means not found, so nuget.org-only repos behave as
before when the token works.

**To adopt:**

- Add `packages: read` to every workflow job that runs `check-version`, `dev release` or a
  `dev workflow` release pipeline. A job with explicit `permissions` gets no packages access
  otherwise, and the gate refuses.
- **Superseded after 4.0.0-beta.31.** Forked workflows that used
  `CheckVersionAbort.FormatAbortReason` should follow [Custom release pipelines](custom-release-pipelines.md).
- Test runfiles that compile the DevCli services file by file must add
  `package-feed-lookup.cs`, `github-packages-credential.cs` and `check-version-outcome.cs`.

## 3.0.0-beta.72+: attestation verify step (`attestation-verifier.cs`, `attestation-config.cs`)

`dev workflow` includes an attestation verify step (kanban tasks 458-010, 458-011) — the
DevCli/public half of "sign locally in ganda, verify in CI." Ganda (private, operator-only)
audits a repo and signs evidence over `(tree sha, check-set hash, timestamp)` into
`refs/notes/ganda-audit`; this package's `AttestationVerifier` rebuilds that evidence and
`workflow-command.cs` shells out to `openssl pkeyutl -verify -rawin` to check the Ed25519
signature — no BCL Ed25519 verify exists, and a crypto NuGet dependency was rejected for this
source-only package's posture, so `openssl` must be on PATH (runners and operator machines) or
the step reports `VerifierUnavailable`.

### `attestation.mode` policy (458-011)

One key for all pipeline modes. Precedence: CLI `--attestation off|warn|require` >
`.timewarp/dev.jsonc` `attestation.mode` > context default.

| `attestation.mode` | PR/merge | Release |
|--------------------|----------|---------|
| unset / blank | warn (advisory) | **require** (hard fail) |
| `off` | skip verify | skip verify |
| `warn` | advisory, do not fail | advisory, do not fail |
| `require` | hard fail if invalid | hard fail if invalid |

Unset release → `require` is the TimeWarp-first default: repos that never set the key keep a
safe release gate. Explicit `"warn"` is advisory on release too (blank ≠ explicit warn).
`"off"` skips verify on both paths (portable/no-ganda consumers). An unrecognized non-blank
value (e.g. `"requiree"`) never silently becomes `off`: PR fail-open treats it as `warn`,
release fail-closed treats it as `require`, and both print
`Warning: unrecognized attestation.mode '<value>' — treating as '<default>'. Valid values:
off, warn, require.`

TimeWarp repos that want **require on both PR and release** should set `"mode": "require"`
explicitly; blank is require-only on release.

### Pipeline shape by mode

- **PR/merge mode**: Step 1 ("Attestation"), before Clean (`1/5..5/5`). Shared policy helper
  applies the table above (`DefaultPrAttestationMode` = Warn). In `warn`, the advisory repeats once more
  immediately before the `SUCCEEDED` banner so it survives scrollback. In `off`, one line
  `Attestation skipped (mode=off).` and no verify.
- **Release mode**: same policy helper in the Step 1/6 gate block after the ancestor-of-master
  check (`DefaultReleaseAttestationMode` = Require). **Honors** `attestation.mode` (no longer an
  unconditional hard gate). The runner never signs; when mode is `require` (including the
  unset default), a missing or invalid attestation aborts with "pull master locally so ganda
  can attest."

CLI break-glass without editing jsonc:

```bash
dev workflow --mode release --attestation off
dev workflow --attestation require
```

`Valid` prints check_set and ts. `FetchFailed` reports “Could not fetch attestation notes for tree `<short>` (`<first Git error line>`) — try again”.
`NoNote` and `RefMissing` report “tree `<short>` is unattested”. Pull requests omit the advice to pull master and run `ganda repo attest` (including in the repeat) and the suggestion to enforce attestation.
`UnknownKey` calls for a DevCli key registry update. `VerifierUnavailable` asks you to install openssl.
`TreeMismatch` and `BadSignature` warn of possible tampering and recommend re-attesting via ganda. `ParseFailure` names the malformed field.

The frozen v1 contract in `AttestationVerifier`’s Design region (notes ref, canonical payload bytes, signature encoding, key registry and rotation) must match ganda’s `documentation/developer/attestation.md` byte-for-byte.

`DecodeSignature` is STRICT: `sig` must be unpadded base64url only (`[A-Za-z0-9_-]`, no `+`, `/`,
or `=`) — any character outside that alphabet is rejected before a decode is even attempted, so a
padded or standard-alphabet re-encoding of an otherwise-valid 64-byte signature is still refused
(same bytes, wrong wire format). The `RefMissing`/`NoNote` classification pins `LC_ALL=C`/`LANG=C`
on the underlying `git fetch`/`git notes show` calls so the English-substring match on their
stderr is locale-stable rather than assuming the runner's locale.

`dev.jsonc` example (see this repo's own `.tools/timewarp/dev-cli/dev.jsonc` for a live, commented
one):

```jsonc
{
  "attestation": {
    "mode": "warn"
  }
}
```

The package also now ships the new public `AttestationNoteDto`, `AttestationVerifier`,
`AttestationEvaluation`, `AttestationVerificationStatus`, `AttestationConfig`,
`AttestationConfigResolver`, `AttestationMode`, `AttestationModeResolution` types (namespace
`DevCli`) — no known downstream equivalent, so no expected collision; listed here for
completeness (`TagAssertion` precedent above). If a consuming repo already declares its own type
under any of these names, the build fails with `CS0101` (duplicate type in namespace `DevCli`).

### Key rotation (public half)

The production private key lives only at `~/.timewarp/ganda/keys/` on operator machines and is
touched only via `ganda repo attest`. DevCli holds public material: `AttestationVerifier.KnownKeys`
maps `key_id` → lowercase hex of the 32-byte raw Ed25519 public key (`tw-audit-1` =
`ea6d9ea94f07d0ffe4d46fa7021115f2d5130b715fced113c8742e1d3be94681`, post-rotation 2026-08-08).

To rotate:

1. Generate the new keypair with `ganda repo attest keygen` on an operator machine (ganda-side
   procedure is canonical in ganda `documentation/developer/attestation.md`).
2. Add the new `key_id` → hex to `KnownKeys` **before** ganda starts signing with it. Keep the
   old `key_id` in the map for a grace window so in-flight notes still verify.
3. Bump and ship TimeWarp.Nuru.DevCli. Consuming repos pick up the registry via the package bump.
4. Ganda then signs with the new key. After the grace window, remove the retired `key_id` in a
   later DevCli bump.

Tests and fixtures use a throwaway keypair via `Evaluate`'s `keyOverride` — never the production
key. **Never** point this verifier's tests, or any consuming repo's config, at
`~/.timewarp/ganda/keys/` — that path is the production signing key and is out of scope for
anything outside `ganda repo attest` itself. `AttestationVerifier.KnownKeys` holds only public
key material (hex).

## 3.0.0-beta.72+: `dev release` cuts tag+Release from props (`release-guard.cs`, `release-command.cs`)

`dev release` cuts tag+Release from props (convention rule 5): reads `<Version>` from
`source/Directory.Build.props`, runs the working-tree/branch/sync/tag-availability/publish-state/
CI-run guards (in that order — see `release-guard.cs`'s Design region), then creates annotated tag
`v{Version}` and the GitHub Release (`gh release create v{Version} --title v{Version}
--generate-notes --verify-tag`, plus `--prerelease` when `<Version>` has a SemVer prerelease suffix
such as `-beta.79`, mirroring NuGet) on the verified commit. `--dry-run` runs every guard and prints the
exact commands without creating anything. Humans type the version exactly once — in the props bump
PR; the tag is derived, never hand-typed.

The package also now ships the new public `GuardVerdict`, `ReleaseGuard`, `ReleaseCommand` types
(namespace `DevCli`) — no known downstream equivalent, so no expected collision; listed here for
completeness (`TagAssertion` precedent above). If a consuming repo already declares its own type
under any of these names, the build fails with `CS0101` (duplicate type in namespace `DevCli`).

This closes the untagged double-break-glass residual for tooling-cut releases noted in the two
entries below: because the tag is created and pushed BEFORE any package is published, any resume
attempt has a concrete, already-existing tag to pin against — `workflow-command.cs`'s tag-pin check
enforces that a partial-publish resume runs from the SAME commit the tag points at (tag precedes
publish → tag-pin enforces same-commit resume). The residual remains only for releases NOT cut
through `dev release` (e.g. a fully manual `git tag` + `gh release create` bypassing this command).

## 3.0.0-beta.72+: package set derived from MSBuild `IsPackable` (`packable-project-service.cs`)

`check-version` (and this repo's own `pack`/`push` in `tools/dev-cli/endpoints/workflow-command.cs`)
used to require a hand-maintained package list — three separate hardcoded lists in some repos
(project paths for pack, package IDs for push, `checkVersionConfig.packages` for the release
gate) that had to be kept in sync by hand. Adding, renaming, or removing a packable project now
needs zero edits: `IPackableProjectService` derives the set from every `source/**/*.csproj` with
`IsPackable=true` (real MSBuild evaluation via `dotnet msbuild -getProperty:IsPackable,PackageId`,
not XML parsing — `IsPackable` is commonly a two-level props default and `PackageId` commonly
derives from `AssemblyName` with no explicit override).

`CheckVersionCommand.Handler` gains a fourth constructor parameter, `IPackableProjectService`;
update any direct construction site (`new CheckVersionCommand.Handler(...)`) to pass one — see
`tools/dev-cli/dev.cs` for the DI registration and `tools/dev-cli/endpoints/workflow-command.cs`
for the call site.

**To adopt:** delete `checkVersionConfig.packages` from `.timewarp/dev.jsonc` (it becomes an
optional override — no longer required) as long as your repo's packable projects live under
`source/` at the repo root.

The package also now ships the new public `IPackableProjectService` / `PackableProjectService`,
`PackableProject` (record), and `MsBuildEvaluationOutput` types (namespace `DevCli`) — no known
downstream equivalent, so no expected collision for `IPackableProjectService`,
`PackableProjectService`, or `PackableProject`; listed here for completeness (`TagAssertion`
precedent above). `MsBuildEvaluationOutput` is a genuinely generic name — flagged explicitly in
case a consuming repo already declares its own type with that name, which would fail with
`CS0101` (duplicate type in namespace `DevCli`).

## 3.0.0-beta.72+: partial-publish resume in `check-version` (`publish-state.cs`)

`check-version` used to be a two-state gate: `alreadyPublished.Count == 0` meant "safe to
release", anything else aborted. That meant a release run that failed partway through the push
loop (some packages published, some not) could never be resumed through the pipeline — the
retry aborted at `check-version` before the push loop's `--skip-duplicate` even got a chance to
make the re-push a no-op.

`check-version` now classifies the package set with the new `PublishStateClassifier` into three
states:

- **None** published — unchanged: "safe to release" (exit 0).
- **All** published — unchanged: abort with the existing "already released" message (exit 1).
- **Partial** (some but not all) — **new, behavior change**: exit 0 with a loud warning block
  listing already-published and missing packages, and a note that the run will resume the push.

Single-package repos are unaffected in shape: 1 of 1 published is still the **All** state and
still aborts.

Resuming a partial publish is only byte-safe when the resume run is the SAME commit that
produced the earlier partial push — this package's warning says so, but does not enforce it.
Enforcement is a release-gate tag-pin check in `tools/dev-cli/endpoints/workflow-command.cs`
(this repo's own dev-cli, not shipped package content): if a local tag `v<version>` already
exists, `HEAD` must be at that tag's commit, or the release aborts with a mismatch error.
**Known residual (accepted):** an untagged double break-glass — two different commits under one
never-bumped, never-tagged version — leaves tag-pin nothing to pin against; full closure arrives
once releases are always cut by tooling that tags first (458-006) or by build-once/promote
(458-002), and until then this narrow case relies on operator discipline.

## 3.0.0-beta.72+: shared `CiMode` / `CiModeDetector` (`ci-mode.cs`)

`workflow-command.cs` previously declared its own internal `CiMode` enum; `ci-mode.cs` now ships
that type in package content. When updating the package, delete any local `CiMode` enum from your
repo's `workflow-command.cs` and use the shared `CiModeDetector` — otherwise the build fails with
`CS0101` (duplicate `'CiMode'` in namespace `DevCli`).

Also note: `workflow_dispatch` now auto-detects `merge` mode (never publishes); break-glass release
requires explicit `--mode release`.

## 3.0.0-beta.72+: git-tag strategy removed

`check-version` now has exactly one methodology: props-version membership in the published NuGet
versions. The `git-tag` strategy is gone — `GitTagCheckService`, the `CheckVersionStrategy` enum,
and the `--strategy`/`--tag` options on `check-version` no longer exist. The release gate instead
asserts (in `dev workflow --mode release`, on `GITHUB_EVENT_NAME == "release"`) that the triggering
tag equals `v` + `<Version>` from `source/Directory.Build.props`, via the new pure `TagAssertion`
service; it also asserts the released commit is an ancestor of master in every release mode
(release event, break-glass, local).

A lingering `checkVersionStrategy` key in `.timewarp/dev.jsonc` is silently ignored on deserialize
(unknown-key tolerance) rather than erroring — remove the key; it does nothing. Repos that copy
this config shape (e.g. timewarp-architecture-style configs) should drop it too.

**Resurrect condition:** tags-as-a-release-ledger only comes back for a repo that ships versioned
releases through a channel other than NuGet (no such repo today). If it does, re-add it deliberately
with membership-across-all-tags semantics (search all tags for the version, like the old
nuget-search membership check) — never compare against `GITHUB_REF_NAME`, which names the tag being
released, not a released tag to search against.

The package also now ships the new public `TagAssertion` / `TagAssertionResult` types (namespace
`DevCli`) — no known downstream equivalent, so no expected collision; listed here for completeness.

## 3.0.0-beta.72+: release mode promotes CI artifacts (`ci-run-promotion.cs`)

Release mode (`dev workflow --mode release`) no longer rebuilds from source. The pipeline was
`tag-gate -> check-version -> clean -> build -> pack -> push`; it is now `tag-gate ->
check-version -> locate-run -> download-artifact -> verify -> push`. Master-merge CI already
builds, tests, and uploads the `.nupkg` set (`Packages-{run_number}`, green-master
upload step in `workflow.yml`); release now locates the successful `workflow.yml` run at the release commit
(push-event preferred over a same-commit release-event run, then newest), downloads that run's
`Packages-*` artifact, verifies the downloaded file names against the derived packable set at the
source version, and pushes those exact bytes. There is no local `dotnet pack` in release mode
anymore — a green run of CI's `pr` pipeline (`build -> verify-samples -> test`) against the exact
commit is now a hard prerequisite for release, not just an aspiration; a commit with no matching
successful run, or one whose only artifact has expired, aborts with `gh run rerun <run-id>`
guidance instead of silently rebuilding and shipping untested bits (kanban task 458-002, parent
458 finding F2 — "release does not ship what is in master, it ships a new build of the same
source").

Locating and downloading the run uses the `gh` CLI (`gh run list`, `gh api
repos/{owner}/{repo}/actions/runs/{id}/artifacts`, `gh run download`) — `workflow.yml` sets
`GH_TOKEN: ${{ github.token }}` and grants the job `actions: write` for CI runners
(keep-last-two prune; release-mode list/download still works); a local or
break-glass release needs `gh` installed and `gh auth login` run first, or the pipeline aborts
with that guidance before attempting anything.

The package also now ships the new public `CiRunSummary`, `RunArtifact`,
`RunArtifactListResponse`, `CiRunPromotion`, `PackagesArtifactOutcome`,
`PackageSetVerification` types (namespace `DevCli`) — no known downstream equivalent, so no
expected collision; listed here for completeness (`TagAssertion` precedent above). If a consuming
repo already declares its own type under any of these names, the build fails with `CS0101`
(duplicate type in namespace `DevCli`).

**458-005 residual (improved, not fully closed):** release mode no longer ships untested local
builds — every pushed package is now the exact, CI-built-and-tested artifact for a specific commit
(a genuine improvement over the prior "rebuild from source at push time" behavior). The untagged
double-break-glass residual noted above is NOT fully closed by this alone, though: two break-glass
attempts from two DIFFERENT commits, run under one never-bumped, never-tagged version, can still
mix — each attempt downloads and pushes a genuinely CI-tested artifact, but `check-version`'s
Partial state plus `--skip-duplicate` do not verify that both attempts came from the SAME commit,
so packages tested at different commits can still end up published together under one version
number. Full closure needs release to be commit-consistent across attempts, which lands with
458-006 (tag-first tooling — tag before build, so a resume has a concrete commit to pin against).
