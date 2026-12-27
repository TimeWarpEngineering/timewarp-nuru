# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: da558b112da3b61eca1a1c4abb4d2ce55f99d554..1f7ef50c77f9ad8d135b9e52ce4e21102b306af4
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: tests/Directory.Build.props:17

Opportunity (deletion). The test projects still list NURU_H004 in NoWarn, with the comment on line 16 'Tests may use private methods for error-throwing handlers'. That reason is now false: H004 is an error and the app is not emitted. Trigger: a test that passes a private static method or a static local function to WithHandler. No handler found in the current tests does this, but the comment invites it. Impact: before this change the build failed with CS0122 or CS0117. Now NoWarn hides the only diagnostic, the test builds, and it throws 'RunAsync was not intercepted' at run time. Checked with one targeted command, to settle whether NoWarn hides an error-severity generator diagnostic: `dotnet run probe.cs` in a temporary folder that imports tests/Directory.Build.props, with a private static handler. With the NoWarn entry it built and threw that exception. With the entry removed it reported 'error NURU_H004: Method 'Hidden' cannot be called from generated code'. Fix: delete NURU_H004 from NoWarn and delete its comment line, keeping the comment's closing marker on the CS8785 line. Recurrence: with the entry gone, the compiler reports H004 in every test project. The review evidence for RR-parsing-10 in task 643 also names this suppression.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/user/features/configuration.md:55

Opportunity, documentation drift. The 'Using Options in Handlers' example passes the local function ConnectToDatabaseAsync to WithHandler, which NURU_H004 now rejects. Trigger: a reader copies the example. Impact: the build fails, though now with a clear message. The example did not compile before this change either. Fix: move the method into an internal static class and pass Handlers.ConnectToDatabaseAsync, as the AOT guide now does. Recurrence: a check that compiles documentation examples (proposed, none exists). Wontfix here: the drift predates this change, and the card says to change only what it names, which is the AOT guide. It should go on a follow-up card.

## Reviewer summary

The change does what the card asks. One accessibility check now covers the method and its containing types, and every local function gets its own NURU_H004 text. NURU_H004 is an error, and the affected app emits nothing. The fallback promise is gone. The local-function advice is gone from H001, H003, the Design region and the AOT guide, and `nameof` is untouched. The implementer's goal restatement matches the task, so there is no misread to record.

One finding is open. `tests/Directory.Build.props:17` still suppresses NURU_H004 for every test project. Before this change, a private handler in a test failed the build with CS0122. Now the error is hidden and nothing is emitted, so the test builds and then throws "RunAsync was not intercepted" at run time. I confirmed this with one targeted probe outside the repo, run with the suppression and again without it. No handler I found in the tests is private or a local function, so deleting the entry should be safe.

A second finding is recorded as wontfix. The example in `documentation/user/features/configuration.md` still uses a local function as a handler. It did not compile before this change either, and the card limits edits to what it names, so it needs a follow-up card.

I did not run the build, the test suite or the audit. The implementer recorded a clean build, 11 of 11 tests in the generator-67 file, and an audit with 0 failures. The record does not show a full test run, so CI has to cover that.

## Reviewer detail

fix pass needed for open findings M1
