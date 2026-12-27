## Goal (implementer restatement)

Reject handlers that generated code cannot call
- Depends on task 680.
- **RR-surface-02:** A local function cannot be a handler, although the error message recommends one.
- **RR-parsing-10:** Constructed: NURU_H004 promises a fallback that does not exist, and the build then fails.
- **Confirm first:** both findings. A local function, and a public method in a private nested class, should each fail to compile today.
- Use one accessibility check over the method and its containing types. Reject every local function with its own text.
- Make NURU_H004 an error, and delete the promise of a fallback from its text. Leave `nameof` alone. That rule is the Design.
- Remove the advice to use a local function from NURU_H001, NURU_H003, the Design region and the AOT guide.
- **Fix:** reject every local function with its own text, remove the advice from H001, H003 and the Design region, and change the guide example (`aot-compilation.md:180`, `:186`). Do it with RR-parsing-10.
- **Fix:** make NURU_H004 an error, do not emit that route, delete the fallback sentence, and check the containing types. Do it with RR-surface-02.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-surface-02, RR-parsing-10. If it does not hold in the current code, drop that part and say so in `work.md`.

- Review M1 — Delete NURU_H004 from NoWarn and delete its comment line, keeping the comment’s closing marker on the CS8785 line.

## Session

- 2026-12-27 implementation in claim 681.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:23:46Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ab8e3c37-14ca-473c-bea3-c67a55e1ab93, max-turns 120, artifacts verdict.json — 2026-12-27T08:27:57Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:31:27Z

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

A temporary Roslyn compilation against the original generator confirmed both findings. A static local function produced NURU_H004 as a warning and CS0117 in NuruGenerated.g.cs. A public method on a private nested class produced CS0122 without a Nuru diagnostic. A private method produced the warning and CS0122. The accessible nested control compiled. The temporary probe was removed.

Task 680 already omits an app with an extraction error. Raising H004 to an error uses that path. The checks leave nameof handling unchanged.

## Results

NURU_H004 now stops generation for apps that register a local function or an inaccessible method group. Both bare and qualified references use Roslyn to check method and containing type accessibility, with an explicit check for file-local types. Local functions get their own message. H001, H003 and the AOT example now recommend handlers that generated code can call. Test projects now report H004 at compile time so invalid handlers cannot silently skip generation and fail at runtime.

### Review disposition

- Outcome: accepted-exceptions after 2 rounds, 0 open. Roster: general (effort 2 in round 1, effort 1 in round 2).
- M1 (suggestion): fixed in 2253d98d8. The test projects no longer suppress NURU_H004.
- M2 (nit): wontfix. The local function example in `documentation/user/features/configuration.md` did not compile before this change, and the card limits edits to what it names. It needs a follow-up card.
- Trail: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`.

### How to validate

- Fix pass 2 repeated the gates below after removing the suppression and its baseline entry for M1.
- Smoke — run the generator test file below against the built analyzer.
- Expect — local functions, private methods and methods hidden by private or file-local types report H004 as an error without generated source or secondary C# errors. An accessible nested handler emits and compiles.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` passed all 11 tests.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings. The report mentions the live task 683, a task store read failure and unmatched paths.
