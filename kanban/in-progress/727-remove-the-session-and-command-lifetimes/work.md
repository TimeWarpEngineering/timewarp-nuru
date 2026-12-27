## Goal (implementer restatement)

- Remove the session and command lifetimes.
- RR-core-04. Under runtime DI, session and command services are also tracked by the container, so they are disposed too often or kept too long.
- RR-emit-08. One service that throws on dispose leaves the REPL command scope half closed.
- Take the list, clear the fields and flag first, then dispose every item and rethrow the collected errors.
- Delete the two caches, the construction provider, the registrations and the emitter paths.
- The lease keeps its scope for AddScoped in the REPL.
- Task 660 edits the same emitters. If both are planned, do this one first.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

2026-12-27. Implementer pass in the task 727 claim.

Confirmed both transient factory paths, the construction provider's root routing, the lease's private disposal-list access and the emitter's cleanup after a fallible await. The original cleanup still tracked scoped and transient instances, so removing the extra lifetimes alone would leave RR-emit-08 open.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:45:29Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:49:38Z
- Conflict: verify found origin/master (57f4efd8a) conflicting in changelog.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T15:45:33Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 40a3dbbe-5304-4e45-807f-2c412981c16f, max-turns 200, artifacts verdict.json — 2026-12-27T15:52:06Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T15:54:43Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T17:14:12Z

## Results

Removed the session and command registrations, caches, construction provider and generator paths. Microsoft DI owns its scope for each REPL command and isolated call. Generated cleanup clears scoped fields and tracking before disposing services in reverse order, then reports all failures together. Updated the lifetime guide and breaking-change notes.

### Review disposition

- Round 1 (2026-12-27, effort 3, roster `general`) reviewed 8e42a84bf. Open: 1 suggestion (M1, stale lifetime text in the unreleased changelog) and 1 nit (M2, unused global using). No bugs. Sent to a fix pass. Files are under `review/round-1/`.
- Round 2 (2026-12-27, effort 1, roster `general`) reviewed the fix delta 8e42a84bf..5919b8bb7. M1 and M2 are fixed and there are no new findings. Files are under `review/round-2/`.
- Round 3 (2026-12-28, effort 1, roster `general`) reviewed the resume delta 5919b8bb7..dc1d7ab8f, which moves one changelog entry. M1 and M2 stay fixed and there are no new findings. A trial merge with origin/master at 88a456771 has no conflicts. Files are under `review/round-3/`.
- Final counts: 0 open, 2 fixed (1 suggestion, 1 nit), 0 wontfix. Disposition: `clean`.

### How to validate

Smoke by running the five files below together with `./bin/dev test`. The REPL regression queues two commands and forces two transient disposal failures in the first.

Expect both failures to appear, every tracked instance to be disposed once and a fresh scoped instance on the second command. Concurrent calls should have distinct scopes in both DI modes.

- `./bin/dev build` passed with zero warnings and errors after correcting a constant name.
- `./bin/dev test` passed all 24 tests across the following files. Generator 51 and routing 35 passed on rerun after fixing fixture diagnostics.
- `tests/timewarp-nuru-tests/generator/generator-51-repl-service-scopes.cs` passed 7 tests.
- `tests/timewarp-nuru-tests/generator/generator-57-singleton-over-per-run-scoped.cs` passed 1 test.
- `tests/timewarp-nuru-tests/generator/generator-58-nuru056-per-run-scoped.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- `tests/timewarp-nuru-tests/routing/routing-35-call-context.cs` passed 7 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report noted another live walk, a task store read failure and unmatched paths.

#### Verify fix pass

Merged origin/master at 57f4efd8a into the task branch. Compared the Removed section of changelog.md with both parents and confirmed the lifetime removal (727) and analyzer packaging change (708) each appear once, unchanged.

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/{green-key-01-rules,pull-request-build-01-classifier}.cs` passed both files in sequence.
- `tests/timewarp-nuru-tests/devcli/green-key-01-rules.cs` passed 23 tests.
- `tests/timewarp-nuru-tests/devcli/pull-request-build-01-classifier.cs` passed 24 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings covering task 716’s live walk, a task store read failure and 32 unmatched paths.

#### Round 1 fixes

- M1. Corrected the Unreleased scope description and removed the obsolete NURU056 example.
- M2. Removed the unused DI extensions import after confirming no callers remain.
- `./bin/dev build` passed. Neither finding named a test file and this pass changed none, so no tests were rerun.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings covering task 716’s live walk, a task store read failure and 32 unmatched paths.

#### Resume validation on 2026-12-28

Moved the 727 removal below the 708 entry so the DevCli removal from 711 can land at the top of the section. The task branch retains both review fixes. No production edits were needed on resume.

- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test` ran the following files together in order. All 24 tests passed.
- `tests/timewarp-nuru-tests/generator/generator-51-repl-service-scopes.cs` passed 7 tests.
- `tests/timewarp-nuru-tests/generator/generator-57-singleton-over-per-run-scoped.cs` passed 1 test.
- `tests/timewarp-nuru-tests/generator/generator-58-nuru056-per-run-scoped.cs` passed 3 tests.
- `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- `tests/timewarp-nuru-tests/routing/routing-35-call-context.cs` passed 7 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. It warned about a live task store read failure and 32 unmatched paths.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Done
