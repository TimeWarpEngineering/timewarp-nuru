# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1f7ef50c77f9ad8d135b9e52ce4e21102b306af4..3894ceef9efe4c4a48b093d915f448b66303310a
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/Directory.Build.props:16

Opportunity (deletion). The test projects suppressed NURU_H004 in NoWarn, which hid the new error and turned a build failure into a run-time 'RunAsync was not intercepted' exception. Fixed in 2253d98d8: the NoWarn entry and its comment line are deleted, the comment still closes correctly on the CS8785 line, and the NURU_H004 count is removed from .tools/timewarp/ganda/audit/suppression-baseline.json. A repo search finds no other NURU_H004 suppression. Recurrence: the compiler now reports H004 in the test projects.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/user/features/configuration.md:55

Opportunity, documentation drift. The 'Using Options in Handlers' example passes the local function ConnectToDatabaseAsync to WithHandler, which NURU_H004 now rejects. Trigger: a reader copies the example. Impact: the build fails, though now with a clear message. Fix: move the method into an internal static class and pass Handlers.ConnectToDatabaseAsync, as the AOT guide now does. Recurrence: a check that compiles documentation examples (proposed, none exists). Wontfix here: the example did not compile before this change either, and the card says to change only what it names, which is the AOT guide. It should go on a follow-up card.

## Reviewer summary

Round 2 has no open findings. The fix pass resolves M1: `tests/Directory.Build.props` no longer suppresses NURU_H004, its comment line is gone, and the matching entry was removed from the audit suppression baseline. An inaccessible handler in a test project now fails the build instead of throwing "RunAsync was not intercepted" at run time.

I searched the repo and found no other NURU_H004 suppression. I also checked the method-group handlers the tests pass to `WithHandler`. The ones I looked up are public or internal and sit in public or internal types, so removing the suppression should not break a test build.

M2 stays wontfix. The example in `documentation/user/features/configuration.md` still passes a local function as a handler. It did not compile before this change, and the card limits edits to what it names. It needs a follow-up card, which has not been filed.

I ran no build, tests or audit this round. The implementer recorded that the fix pass repeated them: a clean build, 11 of 11 tests in the generator-67 file, and an audit with 0 failures and 3 warnings. No full test run is recorded, so CI has to show that every test file still compiles without the suppression. The branch was also 14 commits behind the local master ref when I checked.

I added the review disposition (accepted-exceptions) to `## Results` in `work.md` and left it unstaged for the host. Its trail names `review/round-2/merged.md`, which the host has yet to write.
