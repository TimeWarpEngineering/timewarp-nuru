# Boundary `devcli`

- Reviewer: claude-opus-5-6 / 75cc3ba2-6c60-48be-a01c-49fa0b55edde
- Date: 2026-12-23
- Snapshot: 6459de92a (source checkout HEAD 61681cec1, empty `git status`; the only difference is the excluded host folder)
- Scope: the `devcli` row of `scope.md`, `source/timewarp-nuru-devcli/content/`. File budget 70. All 69 files were read.

Paths are relative to `source/timewarp-nuru-devcli/content/any/`, except paths that start with `source/`, `tools/`, `tests/`,
`.github/` or an org repository name. An org repository name stands for its `master` checkout.

This content is compiled into the dev CLI of about 27 org repositories, so a trigger in any of them counts as produced.

Nothing in the repository was built. "Checked" below means one of these:

- `dev doctor` was run without `--fix`, with the `bin/dev` that was already in the org checkout.
- A two-file project was restored in a temporary folder, with an extra feed.
- A text search was run over the org `master` checkouts.

"Read" means the code was read and the failure was not run.

This reviewer is the same model as the earlier boundary reviewers, and read the findings index first. Agreement between the
files is not independent confirmation.

## Findings

Ranked: Violations with a produced trigger, then constructed ones, then Opportunities.

### RR-devcli-01

**Kind:** Violation. **Title:** The release job is copied into each repository, and most copies lack the attestation gate that `dev release` promises.

**Location:** `services/release-attestation-guard.cs:7-12`; `:104-107`; `services/attestation-config.cs`;
`services/check-version-outcome.cs:5-13`; `endpoints/release-command.cs:30-34`

DevCli ships the decisions of the release job: which CI run to promote, whether the tag is right, whether the tree is attested,
why a version check failed. It does not ship the job. Each repository has its own `workflow*.cs` files that call these pieces, or
do not.

`dev release` assumes they do. Its Design region says a local pass "means the job's attestation gate passes too". When the note
is missing it tells the operator that the release job "verifies this tree with attestation.mode=require and would abort".

- **Checked**, by text search:
  - The `workflow*.cs` files hold about 14,300 lines in 27 repositories. Fourteen have their own `CheckTagPinAsync`.
  - Eighteen repositories push packages with no attestation gate: Roslynk, amina, amuru, build-tasks, builder, contracts, dev-tools,
    flexbox, heroicons, jaribu, mediator, muundo, pele, ramani, source-generators, state, taratibu, terminal. Architecture, ganda,
    multiavatar and nuru have the gate.
  - Ten repositories still print "version already released" for every failed version check: Roslynk, amuru, builder, contracts,
    dev-tools, ganda, muundo, pele, ramani, taratibu. `check-version-outcome.cs` was written to end that (task 536).
- **Trigger (produced):** a release published in one of the eighteen repositories without `dev release`, for example from the GitHub
  page. The job publishes an unattested tree. For the second copy error: any NuGet lookup failure in one of the ten.
- **Impact:** the only attestation gate in those repositories is a local command that a person can skip. The message about the job is
  false there. Every later fix to the job has to be made up to 27 times.
- **Fix:** ship the release job from DevCli, with partial-method hooks for what differs, as `DevAuditChecks` already does. Then delete
  the copies. If that is too large for one step, ship the gate sequence first (tag pin, attestation, version, promotion), because
  it is the part that must not differ.
- **Recurrence:** a proposed `ganda repo audit` check that a repository which pushes packages calls the shared gate.

### RR-devcli-02

**Kind:** Violation. **Title:** `dev doctor` fails a valid `global.json`.

**Location:** `services/dev-doctor-dotnet-checks.cs:35-41`; `:67-94`

`ReadRequest` returns null both for a file that does not parse and for a file with no `sdk.version`. The check fails in both cases
and says "fix global.json". `sdk.version` is optional.

- **Checked:** `./bin/dev doctor --only dotnet-sdk,dev-binary` exits 1 in build-tasks, dev-tools, jaribu, multiavatar and muundo.
  Their file is `{"test":{"runner":"Microsoft.Testing.Platform"}}`. Software has the same file, but its `bin/dev` has no doctor yet.
- **Trigger (produced):** `dev doctor` in any of these six repositories.
- **Impact:** a healthy checkout fails, and the remedy asks for an edit to a correct file.
- **Fix:** no `sdk.version` means no request: pass, as when there is no file. Only a file that does not parse fails. Return the two
  cases as different values, not one null.
- **Recurrence:** a test beside `Global_json_request_names_version_and_roll_forward` with the test-runner-only file.

### RR-devcli-03

**Kind:** Violation. **Title:** `dev doctor --fix` copies the GitHub token out of the keyring into a clear-text file.

**Location:** `services/dev-doctor-nuget-checks.cs:20-21`; `:217-228`

The fix runs `dotnet nuget add source ... --password <token> --store-password-in-clear-text`. The Design region accepts this
because it is "the same token gh already keeps on disk".

- **Checked:** on this machine `gh auth status` reports the token in the **keyring**, with the scopes `admin:org`, `gist`,
  `read:packages` and `repo`. Doctor offers this fix here, in timewarp-state. The fix was not run.
- **Trigger (produced):** `dev doctor --fix` in timewarp-state on this machine.
- **Impact:** a token that can administer the organization ends up in the user's `NuGet.Config` in clear text. It is also on the
  `dotnet` command line while the command runs, where other processes of the machine can read it. The fix is classed as `Local`, so
  `--fix` applies it without asking.
- The other stated reason did not reproduce. The Design says a source with no credential makes "every restore that reads the user
  config fail with 401". **Checked:** with the feed added and no credential, or a wrong one, the feed answered `NotFound` and the restores
  of `Humanizer.Core` and `TimeWarp.Nuru` passed. A package that is only on that feed was not tried.
- **Fix:** delete the token part of the fix. RR-devcli-04 removes most of the need for the source. Where a repository does need it,
  print the command and let the person choose a token with `read:packages` only.
- **Recurrence:** a proposed analyzer or audit rule that bans `--store-password-in-clear-text` in dev CLI code.

### RR-devcli-04

**Kind:** Violation. **Title:** Doctor requires the GitHub Packages feed in repositories that do not use it.

**Location:** `services/dev-doctor-nuget-checks.cs:12-19`; `:153-183`; `:257-276`

`nuget-version-service.cs:30-45` records the rule: "a repo must not depend on a feed it does not publish to" (task 564). Feeds are
declared in `dev.jsonc`, and the default is nuget.org only. The two doctor checks were not changed to match. They always want the
feed, and a missing credential **fails** with the reason that `check-version` and `release` need it. Since task 564 they do not,
unless the repository declares the feed.

- **Checked:** doctor warns in nuru and in state. In nuru the remedy says to add the feed to a `nuget.config` that clears it on
  purpose. No org `dev.jsonc` declares `github-packages`, and only ganda's `nuget.config` lists the feed.
- **Trigger (produced):** `dev doctor` in nuru. On a machine with no GitHub token, the credential check fails in every repository.
- **Impact:** a permanent warning that must be ignored, and a remedy that would undo a decision.
- **Fix:** run both checks only when `PackageFeedsResolver` returns GitHub Packages, or when the checkout's `nuget.config` lists the
  feed. Otherwise report them as not applicable.
- **Recurrence:** a test with a default `dev.jsonc` that expects neither a warning nor a failure.

### RR-devcli-05

**Kind:** Violation. **Title:** The stale-binary check misses changes that arrive through the package pin.

**Location:** `services/dev-doctor-dev-binary-check.cs:51-62`

The check compares `bin/dev` with files under `tools/dev-cli/`. Most of the shared code is not there. It comes from the DevCli
package, whose version is in `Directory.Packages.props`.

- **Checked:**

  | Repository | `bin/dev` | `Directory.Packages.props` | Doctor |
  |------------|-----------|----------------------------|--------|
  | nuru | 12:45:55 | 13:00:51, from a package refresh | pass |
  | state | 08:38:46 | 09:30:02, from a package refresh | pass |

- **Trigger (produced):** any package wave, followed by `dev doctor`.
- **Impact:** the one check for a stale binary passes in the most common stale case. Commands and audit checks then run from the old
  package.
- **Fix:** use one rule. Ganda already has a better one: `timewarp-ganda-audit/dev-cli-freshness.cs` compares the commit stamped in the
  binary with the inputs of its build. Move that rule to DevCli and let ganda use it. The smallest fix is to add
  `Directory.Packages.props`, `Directory.Build.props` and `global.json` to the compared files.
- **Recurrence:** a test beside `Dev_binary_older_than_a_dev_cli_file_warns` with a newer `Directory.Packages.props`.

### RR-devcli-06

**Kind:** Violation. **Title:** A pull request that changes only a local GitHub action skips build and test.

**Location:** `services/pull-request-build-classifier.cs:10-14`; `:76-78`; `:319-343`

`.github/**` does not build, except `.github/workflows/**`. A composite action under `.github/actions/` is part of the workflow, but
it counts as a file that cannot break the build.

- **Checked:** two org repositories have local actions. Nuru uses `.github/actions/setup-dotnet` in every job, and its `buildPaths` do
  not list the folder. Architecture found the gap and lists it by hand. Both have commits that change only the action (nuru
  21e807bd7, from before the classifier; architecture 30f9e8bf3).
- **Trigger (produced):** the next change to nuru's `setup-dotnet` action alone.
- **Impact:** the pull request is green and nothing has run the changed action. The first run is on master.
- **Fix:** let `.github/actions` build by default, next to `.github/workflows`. Ganda's `WorkflowChangeFilter` holds the same list
  with a parity test, so change both. Then delete architecture's entry.
- **Recurrence:** a row for `.github/actions/x/action.yml` in the classifier's test and in the parity test.

### RR-devcli-07

**Kind:** Violation. **Title:** A failed fetch of the attestation notes is reported as a missing attestation.

**Location:** `services/attestation-verify-runner.cs:55-65`; `:92-101`; `services/release-attestation-guard.cs:98-101`

The runner fetches the notes ref and looks at the result for one thing only: whether the remote has no such ref. Any other failure
is dropped. If the note is then not found locally, the outcome is `NoNote` with a null detail.

- **Trigger (produced):** a network or login failure during the fetch, in a checkout that has no local copy of the note. Read.
- **Impact:** the message says the tree is not attested, and the remedy is to attest it again. The real cause is never shown.
- **Fix:** add a `FetchFailed` status that carries the first line of the git error, with the remedy to try again. A closed status is
  better than a detail string, because the remedy is chosen by status.
- **Recurrence:** a test with an `origin` URL that does not exist.

### RR-devcli-08

**Kind:** Violation. **Title:** After an interrupted release, the tag guard gives the wrong advice.

**Location:** `endpoints/release-command.guards.cs:252-288`; `services/release-guard.cs:171-189`

`dev release` creates a local tag and then pushes it. A failed push deletes the tag. A cancel or a crash between the two does not.
The next run finds the tag "locally (not on origin)" and says "resume from that commit via break-glass, or bump the version".

- **Trigger (produced):** Ctrl+C, or a crash, during `git push`. Read.
- **Impact:** nothing was released, so neither action is right. The operator spends a version number or starts the break-glass
  path. The right step is `git tag -d`.
- **Fix:** give the local-only case its own reason, with that command. `CheckTagAvailability` already tells the cases apart. It could also
  avoid the state: push the object to the tag ref and create no local tag.
- **Recurrence:** `Tag_local_only_fails_naming_local` asserts the remedy as well as the place.

### RR-devcli-09

**Kind:** Violation, constructed. **Title:** A failed `git status` reads as a clean tree.

**Location:** `endpoints/release-command.cs:162-168`

The exit code is not checked, and the guard receives only the output. Empty output passes. `dev-audit-tree-stamp.cs:49` and
`benchmark-base-checkout.cs` check the exit code of the same command.

- **Trigger (constructed):** `git status` fails while the later git steps work. No org case is known.
- **Impact:** the clean-tree guard passes without having looked. The release target comes from a commit, so the damage is small.
- **Fix:** refuse on a nonzero exit code.
- **Recurrence:** RR-devcli-15: one git helper that returns either output or an error.

### RR-devcli-10

**Kind:** Violation, constructed. **Title:** `check-version` says "safe to release" for a version below the latest one.

**Location:** `endpoints/check-version-command.cs:216-241`; `services/prerelease-distance.cs:75`

A source version that was never published but is older than the latest published one gets the "behind" line. Then it gets the green
"✓ Version in source is new — safe to release." and exit code 0. `--strict` does not catch it, and `dev release` does not look.

- **Trigger (constructed):** a version typed too low, or a revert of the version line after a release with a number skipped. No org
  repository is in this state.
- **Impact:** a release that no consumer picks up, because the older published version is higher.
- **Fix:** fail when the source version is lower than the latest one. The Purpose region claims only "has not already been released",
  so widen it in the same change.
- **Recurrence:** a "behind" row in the version guard's test matrix.

### RR-devcli-11

**Kind:** Violation, constructed. **Title:** The AOT toolchain check requires tools the SDK can do without.

**Location:** `services/dev-doctor-dotnet-checks.cs:97-148`

On Linux the check requires `clang` and the zlib headers. In ILCompiler 11.0.1, `Microsoft.NETCore.Native.Unix.targets` falls back to `gcc` when `clang` is
missing (`:343-348`), and uses the system zlib only when the runtime pack has no `libz.a` (`:37`). The pack has one.

- **Trigger (constructed):** a Linux machine with `gcc` and no `clang`. The targets were read; no such build was run.
- **Impact:** a machine that can build is told to install packages.
- **Fix:** accept `clang` or `gcc`, and drop the zlib check.
- **Recurrence:** none in code. A comment that names the ILCompiler version it was checked against would show its age.

### RR-devcli-12

**Kind:** Violation, constructed. **Title:** Cancelling a benchmark during its checkout leaves the worktree behind.

**Location:** `services/benchmark-base-checkout.cs:47-75`

`CreateAsync` deletes its temporary folder when `git worktree add` returns an error, but not when the call is cancelled. The caller has no
object to dispose yet.

- **Trigger (constructed):** Ctrl+C in the short time of `git worktree add`. Read.
- **Impact:** a folder under the temp directory, and an entry in `git worktree list` until the next prune.
- **Fix:** a `try`/`catch` around the call that removes the folder, prunes, and throws again.
- **Recurrence:** a cancel case in `tests/timewarp-nuru-tests/devcli/benchmark-03-base-checkout.cs`.

### RR-devcli-13

**Kind:** Opportunity. **Title:** Delete `DevAuditTreeStamp`.

**Location:** `services/dev-audit-tree-stamp.cs`; `services/dev-audit-runner.cs:16`; `:59`; `:91-94`

- **Checked:** no repository uses it. Ganda was the only user and replaced it with `DevAuditBuildInputStamp` (task 863). What remains
  are the class, its test, and text in four documents.
- Its key also leaves out the binary that runs the checks. A stale `bin/dev` (RR-devcli-05) can record a pass for a tree whose new
  checks never ran.
- The runner's Design says that a cache which throws "counts as no key". Only the key call is guarded. An exception from `HasPass` or
  `RecordPass` ends the command, in the second case after every check has passed.
- **Fix:** delete the 150-line class, its test and its documentation. Keep `IDevAuditPassCache`, which ganda implements. Guard the two
  calls, or correct the Design.
- **Recurrence:** none needed.

### RR-devcli-14

**Kind:** Opportunity. **Title:** Every consumer compiles code that one repository, or none, uses.

**Location:** `services/nupkg-layout-check.cs:43`; `:89`; `services/packable-project-service.cs:252-257`;
`services/dev-cli-config-locator.cs:14-15`; `:58-64`

- `NuruRequiredPackageEntries` and `ReadPackedAssemblyBuildInfo` describe nuru's own package. Only nuru calls them. `FindMissing` is
  used by nuru and four other repositories. Move the first two to nuru's `tools/dev-cli/`. RR-package-08 covers the list's content.
- `ParseGetPropertyOutput` is called only by a test. `TryParseGetPropertyOutput` does the work.
- No org `master` has the pilot config path `.tools/devcli/dev.jsonc`. Only Roslynk has the legacy path `.timewarp/dev.jsonc`, and it
  pins 4.0.0-beta.12, so it does not run this locator.
- **Fix:** move the nuru parts. Delete the wrapper and both old paths, and move Roslynk's file when it takes a new pin. Most of
  the 174-line locator exists to rank the old paths and to warn about them.
- **Recurrence:** a proposed `ganda repo audit` check that a public DevCli member has a caller in an org repository.

### RR-devcli-15

**Kind:** Opportunity. **Title:** Results travel through the process exit code, and two commands repeat the version check.

**Location:** `endpoints/check-version-command.cs:71`; `:102-210`; `endpoints/release-command.cs`;
`endpoints/release-command.guards.cs:91-179`

`check-version` and `release` each find the package set, choose the feeds, loop over the lookups and classify the result. The
handlers report failure by setting `Environment.ExitCode` and returning. A caller that wants to know why reads the property
`LastCheckVersionOutcome` afterwards. `release-command.cs` and its guards set the exit code twenty times.

- **Checked:** repositories build `CheckVersionCommand.Handler` by hand and call it as a library, in ten places. Their release files use
  `Environment.ExitCode` 131 times. The ten stale messages in RR-devcli-01 come from callers that never read the property.
- **Fix:** one service that returns a closed outcome: new, partly published, all published, lookup failed, or no packages. Both commands
  and the release job switch on it. Give the guards of `dev release` the same shape: an ordered list of steps that each return a
  verdict, with one place that prints and sets the exit code.
- This does not propose a Ramani machine. Task 568 evaluated one for this pipeline and decided "not now", because the steps are a
  straight line and the lasting state is outside the process. The code still fits that reason.
- **Recurrence:** the exhaustive switch on the closed outcome.

### RR-devcli-16

**Kind:** Opportunity. **Title:** Documentation drift: the attestation option has two names.

**Location:** `services/dev-cli-config-locator.cs:10`; `source/timewarp-nuru-devcli/dev-config.md:10`;
`source/timewarp-nuru-devcli/dev-doctor.md:73`

Nuru's option is `--attestation` (`tools/dev-cli/endpoints/workflow-command.cs:71`). `attestation-config.cs:35` and the migration notes have
it right. The locator's Design region and `dev-config.md` say `--attestation-mode`. `dev-doctor.md` repeats the 401 claim that did not
reproduce in RR-devcli-03.

- **Trigger (produced):** a reader who copies the option from `dev-config.md`.
- **Impact:** an unknown option.
- **Fix:** correct the three places.
- **Recurrence:** if the release job ships from DevCli (RR-devcli-01), the option is defined once, beside its documentation.

## Checked, with no finding

- **NuGet lookup** fails closed: only a 404 counts as "not published". Timeouts, other codes and bad JSON abort.
- **Version comparison** follows SemVer order, and handles numeric identifiers of any length.
- **Packable projects.** A project that MSBuild cannot evaluate stops the command. It is not left out.
- **Attestation verification.** The payload form, key lookup, tree match and signature handling agree with the Design region.
- **Finding a release target.** The walk past kanban-only commits refuses on the first other path. No org `master` has a file name that git would
  quote, so the path test is sound for them. Each has a normal fetch refspec, so `git fetch origin master` updates `origin/master`.
- **Version in props.** Every org `<Version>` is a literal, which is what `PropsVersionReader` expects.
- **Benchmark statistics.** Ratio, spread, noise band and verdict agree with the Design region and the readme.
- **`dev doctor` in ganda** reported an old `bin/dev` correctly, where a file under `tools/dev-cli/` was newer.
- **Already recorded elsewhere:** the wrong readme in the package (RR-package-03), missing dependencies (RR-package-12), and a missing
  executable that throws (RR-hosts-03).

## Notes for the challenger

- Quickest to check: 02 (run doctor in timewarp-jaribu), 05 (compare two file times), 06 (read three lines and one workflow).
- For 01, the lists come from text searches for `Attestation`, `attest` and the abort message. State has a pull request path that reads
  unsigned `dev ci` notes, but no gate in its release step. Whether each release job should require attestation is the default
  in `attestation-config.cs`. None of the eighteen sets
  `attestation.mode`, so none has recorded that it opts out.
- For 03, no fix was run and no token was printed. The restore tests ran against the live feeds, from one machine.
- For 04 and 05, times and warnings are from one machine on 2026-12-23.
- 07, 08 and 12 were read, not run.
- For 10, one can argue that it is an evidence gap: the Purpose region does not promise the check.

## Coverage

| Area | Status | Reason |
|------|--------|--------|
| `source/timewarp-nuru-devcli/content/` | examined | every file read |
| `readme.md`, `dev-audit.md`, `dev-config.md`, `dev-doctor.md` of DevCli | examined | read and compared with the code |
| `dev-test.md`, `migration-notes.md` of DevCli | sampled | first part, and a search for the attestation option |
| DevCli tests, `tests/timewarp-nuru-tests/devcli/` | sampled | file names, and test names in five files |
| Windows and macOS behavior | unverified | not available to the reviewer |
| Org repositories | sampled | text searches of `master` checkouts and `dev doctor` without `--fix`, not a review of them |

Status: complete
