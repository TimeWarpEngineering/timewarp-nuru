# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a0e8fc663376f73cd3c89a28f8a369b0efc83f3c..1026acc6c11a681f6cb4e15bf8bb99dcbbfe8cf9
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
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/services/dev-doctor-nuget-checks.cs:18

Opportunity. The Design region still says a source added with no credential would make every restore that reads the user config fail with 401. This task corrected the same claim in dev-doctor.md:73, so the two texts now disagree. Trigger (produced): a person or agent reads the Design region as intent. Impact: a wrong reason for the token write; no behavior is wrong. Fix: say that requests to GitHub Packages without credentials can return 401. Recurrence: none proposed; prose cannot be checked cheaply. Wontfix rationale: this card limits changes to what it names and does not name this sentence. The sentence justifies the token write that task 724 removes, so task 724 should correct it there.

## Reviewer summary

Round 1 review of task 721 found no open findings. The change edits only comments and documentation, and each corrected text matches the current code.

What I checked by reading:
- The NuruRouteAttribute Design region now describes interceptors. The discovery sample, BooleanConverter and TelemetryBehavior texts no longer make the old claims, so dropping them was right, and work.md says so.
- The option is `--attestation` in workflow-command.cs, and no `--attestation-mode` remains outside kanban.
- NuGetVersionService contacts GitHub Packages only when a repository declares that feed, so the new doctor sentence is right. The unconditional credential check stays for task 723.
- The release guide matches workflow.yml and green-key-skip.cs on the four parallel stages, pack-only, skip with attestation, carried packages, and keeping two artifacts for seven days.
- The build-command comment and the `dev format` sentence match the code.

One nit is recorded as wontfix. The doctor Design region still gives the "every restore fails with 401" reason that this task corrected in dev-doctor.md. This card does not name that sentence, and task 724 changes the token write it justifies. Task 724's card does not mention the sentence, so its implementer should be told.

The implementer's restatement matches the task, so there is no misread to record. I ran no build, tests or audit. The recorded Results show a passing build and an audit with zero failures and three warnings. I added the review disposition to work.md and wrote review/disposition.md, both left unstaged.
