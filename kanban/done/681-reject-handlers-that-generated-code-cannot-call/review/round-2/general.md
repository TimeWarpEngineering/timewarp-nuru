# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1f7ef50c77f9ad8d135b9e52ce4e21102b306af4..3894ceef9efe4c4a48b093d915f448b66303310a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tests/Directory.Build.props:16

Opportunity (deletion). The test projects suppressed NURU_H004 in NoWarn, which hid the new error and turned a build failure into a run-time 'RunAsync was not intercepted' exception. Fixed in 2253d98d8: the NoWarn entry and its comment line are deleted, the comment still closes correctly on the CS8785 line, and the NURU_H004 count is removed from .tools/timewarp/ganda/audit/suppression-baseline.json. A repo search finds no other NURU_H004 suppression. Recurrence: the compiler now reports H004 in the test projects.

### M2 — Severity: nit — Status: wontfix

- Location: documentation/user/features/configuration.md:55

Opportunity, documentation drift. The 'Using Options in Handlers' example passes the local function ConnectToDatabaseAsync to WithHandler, which NURU_H004 now rejects. Trigger: a reader copies the example. Impact: the build fails, though now with a clear message. Fix: move the method into an internal static class and pass Handlers.ConnectToDatabaseAsync, as the AOT guide now does. Recurrence: a check that compiles documentation examples (proposed, none exists). Wontfix here: the example did not compile before this change either, and the card says to change only what it names, which is the AOT guide. It should go on a follow-up card.

## Reviewer notes

Reviewed the delta since round 1: commit 2253d98d8 (the test props, the suppression baseline and work.md) and the kitchen commits around it. The product source has not changed since round 1.

M1 is fixed as asked. The baseline edit only removes an entry, so it tightens the check. Because the error is now visible in test projects, I checked the method-group handlers used in the tests against their declarations. Those I looked up are public or internal, in public or internal types. I found no private or local-function handler outside the generator-67 source strings that test the rule on purpose.

The goal restatement still matches the task, with the M1 fix added as a line, so there is no misread to record. The Results record covers the fix pass: build, the generator-67 tests and the audit were repeated. It does not include a full test run, which is left to CI. No new findings.
