# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: da558b112da3b61eca1a1c4abb4d2ce55f99d554..1f7ef50c77f9ad8d135b9e52ce4e21102b306af4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tests/Directory.Build.props:17

Opportunity (deletion). The test projects still list NURU_H004 in NoWarn, with the comment on line 16 'Tests may use private methods for error-throwing handlers'. That reason is now false: H004 is an error and the app is not emitted. Trigger: a test that passes a private static method or a static local function to WithHandler. No handler found in the current tests does this, but the comment invites it. Impact: before this change the build failed with CS0122 or CS0117. Now NoWarn hides the only diagnostic, the test builds, and it throws 'RunAsync was not intercepted' at run time. Checked with one targeted command, to settle whether NoWarn hides an error-severity generator diagnostic: `dotnet run probe.cs` in a temporary folder that imports tests/Directory.Build.props, with a private static handler. With the NoWarn entry it built and threw that exception. With the entry removed it reported 'error NURU_H004: Method 'Hidden' cannot be called from generated code'. Fix: delete NURU_H004 from NoWarn and delete its comment line, keeping the comment's closing marker on the CS8785 line. Recurrence: with the entry gone, the compiler reports H004 in every test project. The review evidence for RR-parsing-10 in task 643 also names this suppression.

### M2 — Severity: nit — Status: wontfix

- Location: documentation/user/features/configuration.md:55

Opportunity, documentation drift. The 'Using Options in Handlers' example passes the local function ConnectToDatabaseAsync to WithHandler, which NURU_H004 now rejects. Trigger: a reader copies the example. Impact: the build fails, though now with a clear message. The example did not compile before this change either. Fix: move the method into an internal static class and pass Handlers.ConnectToDatabaseAsync, as the AOT guide now does. Recurrence: a check that compiles documentation examples (proposed, none exists). Wontfix here: the drift predates this change, and the card says to change only what it names, which is the AOT guide. It should go on a follow-up card.

## Reviewer notes

Reviewed the full diff against the task and the implementer's restatement: the handler validator, the H001, H003 and H004 descriptors, the analyzer release table, the AOT guide and the new generator-67 tests. Also read the route-dispatch call site, the per-app error handling in nuru-generator.model.cs, and the method-group handlers used in the tests and samples.

The merged method-group check is correct. Local functions are tested before the static check, so both forms get H004 and not H001. Roslyn's accessibility check from the assembly covers private, protected and private protected methods and their containing types, and file-local types are handled explicitly. An error on a route marks its app as failed, so no source is emitted. The tests assert the severity, the text, empty generated source and no secondary compile errors, and they include an accessible nested control. The handlers found in the tests and samples are internal or public.

The gap is the leftover NURU_H004 suppression in the test props (M1). It hides the new error and turns a build failure into a run-time exception. One user guide still shows a local function handler (M2), which predates this change and is outside the card.

The recorded results cover a clean build, the changed test file and the audit. They do not include a full test run, which is left to CI.
