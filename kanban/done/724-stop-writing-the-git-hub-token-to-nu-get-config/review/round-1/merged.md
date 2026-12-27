# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2536a69e6e7b81a64a45cd385796a9a08332f8c2..8f821589b5495730a9db2482d59b29c92cab7a73
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 2 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:196

Violation, constructed. The printed command fails when the user NuGet.Config does not exist. The removed fix created an empty file first; the new remedy does not mention that step. Trigger (constructed): dev doctor runs on a machine where the user config was never created or was deleted. Checked with one targeted command, `dotnet nuget add source ... --configfile <missing file>` in a temporary home, because the removed code created the file first: it exited 1 with "File ... does not exist". After a `dotnet restore` in the same home the file existed and the command succeeded. Building ./bin/dev or running dev.cs as a runfile involves a restore, so the file normally exists. Impact: the person gets a clear dotnet error and must create the file. Fix: when the file is missing, say in the remedy to run `dotnet nuget list source` or a restore first. Recurrence: a remedy assertion in the existing missing-config test. Wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-check.cs:14

Opportunity. The NeedsHuman description lists three reasons: sudo, an interactive login, or an edit to a tracked file. The new source remedy is a fourth: it needs a secret the person must choose. The same list is in dev-doctor.md at lines 77 and 136. Trigger (produced): a check author reads the list to classify a remedy that stores a credential. Impact: the list is incomplete, but behavior is correct. Fix: add "or a secret the person must supply" in the three places. Recurrence: keep the reasons in one place and have the guide point to it. Wontfix: the operative rule, that --fix prints the remedy and never runs it, still holds; the source check's own Design region gives the reason; and the card limits the change to what it names.

## Reviewer summary

The change does what the task asks. `dev doctor --fix` no longer looks up a GitHub token for the source check, writes one, or creates a NuGet.Config. When a declared feed is missing, doctor prints a `dotnet nuget add source` command with placeholders and asks for a dedicated token with only read:packages, marked as something the person runs. The false claim that gh already keeps the token on disk is gone from the Design region. The rule that doctor asks for the feed only in repositories that declare it came from task 723 and still holds.

I found no bugs. Two nits are recorded as wontfix: the printed command fails if the user NuGet.Config does not exist, and the NeedsHuman descriptions do not mention a remedy that needs a secret.

I did not run the build, tests or audit; I relied on the implementer's record (build passed, 17 tests passed, audit had zero failures). I ran one targeted check in a throwaway home folder with a placeholder password: the printed `dotnet nuget add source` command, first with no user config, then after a `dotnet restore`. It exited 1 with "does not exist" the first time. The restore created the file, and the command then succeeded.

The goal restatement matches the task, so there is no misread to record. I added the review disposition to work.md and left it unstaged. The branch is 4 commits behind origin/master, and those commits touch only kanban files.
