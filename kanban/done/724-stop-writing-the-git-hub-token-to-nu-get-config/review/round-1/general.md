# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 2536a69e6e7b81a64a45cd385796a9a08332f8c2..8f821589b5495730a9db2482d59b29c92cab7a73
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:196

Violation, constructed. The printed command fails when the user NuGet.Config does not exist. The removed fix created an empty file first; the new remedy does not mention that step. Trigger (constructed): dev doctor runs on a machine where the user config was never created or was deleted. Checked with one targeted command, `dotnet nuget add source ... --configfile <missing file>` in a temporary home, because the removed code created the file first: it exited 1 with "File ... does not exist". After a `dotnet restore` in the same home the file existed and the command succeeded. Building ./bin/dev or running dev.cs as a runfile involves a restore, so the file normally exists. Impact: the person gets a clear dotnet error and must create the file. Fix: when the file is missing, say in the remedy to run `dotnet nuget list source` or a restore first. Recurrence: a remedy assertion in the existing missing-config test. Wontfix: constructed trigger, recorded once; does not block.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-check.cs:14

Opportunity. The NeedsHuman description lists three reasons: sudo, an interactive login, or an edit to a tracked file. The new source remedy is a fourth: it needs a secret the person must choose. The same list is in dev-doctor.md at lines 77 and 136. Trigger (produced): a check author reads the list to classify a remedy that stores a credential. Impact: the list is incomplete, but behavior is correct. Fix: add "or a secret the person must supply" in the three places. Recurrence: keep the reasons in one place and have the guide point to it. Wontfix: the operative rule, that --fix prints the remedy and never runs it, still holds; the source check's own Design region gives the reason; and the card limits the change to what it names.

## Reviewer notes

Reviewed the three product files in the diff (dev-doctor-nuget-checks.cs, dev-doctor.md, doctor-03-checks.cs), plus the check interface, the runner's remedy output, the check registration, the other users of GitHubPackagesCredential, the task 643 finding behind the card, and the recorded Results.

Correctness: the source check no longer resolves a token, starts a process or writes a file. It uses the interface's default FixAsync, and the runner calls FixAsync only for Local results, so --fix cannot write NuGet configuration through this check. The remedy holds only placeholders, quotes the config path, and adds the clear-text option only off Windows. The cleared-by-checkout and undeclared-feed paths are unchanged. The credential check still uses the shared lookup.

Deletions: the constructor's credential delegate and the whole fix body are gone, and no caller is left on the old constructor. The guide no longer describes the removed behavior.

Tests: the two tests of the old token-dependent behavior became one test that asserts the exact command, the NeedsHuman class, the no-fix outcome and that no file is created. This is a stated behavior change, not a weakened check. The recorded build, test and audit results cover the change.

Conclusion: approve, with two nits recorded as wontfix.
