## Goal (implementer restatement)

Make the benchmark tools fail cleanly
- **RR-package-05:** The AOT benchmark script fails without hyperfine, and can report old timings as new.
- **RR-devcli-12:** Constructed: cancelling a benchmark during its checkout leaves the worktree behind.
- `aot-benchmark.cs` stops when `hyperfine` is missing, and reports only results from its own run.
- A cancelled benchmark checkout removes its worktree.
- **Where:** `runfiles/aot-benchmark.cs:158-168`, `:252`
- **Fix:** look for the program on the path first. Pass the result of this run to `GenerateReport` instead of testing for a file.
- **Where:** `services/benchmark-base-checkout.cs:47-75`
- **Fix:** a `try`/`catch` around the call that removes the folder, prunes, and throws again.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

Task 676 implementation, 2026-12-27. Confirmed the direct hyperfine invocation, report file check and unguarded checkout are still present.

The standalone script failed to compile with CS0103 for DotNet.Publish. Added its centrally versioned TimeWarp.Amuru.Tools reference to the runfile. The checkout test compiler flagged TWA0023 on the new local variable. Renaming it to benchmarkBaseCheckout cleared the diagnostic.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:46:32Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session c0f57445-1118-4917-aa6a-35ec1ef574db, max-turns 80, artifacts verdict.json — 2026-12-27T06:48:58Z

- Fix pass 2 confirmed the single --force cleanup and the unchecked hyperfine exit code in the paths named by M1 and M2. The goal and checklist above still apply.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T06:55:55Z

- Fix pass 3 confirmed M3. Stage the JSON alongside the Markdown, publish both only after hyperfine succeeds and produces both files, and clean up both temporary paths.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T07:04:10Z

## Results

The AOT script checks PATH before invoking hyperfine and generates a compatibility report without timings when measurement is skipped. If hyperfine fails or omits either export, the script exits 1 and keeps the previous Markdown and JSON files untouched. Only a successful run publishes new timings. Failed or cancelled base checkouts now remove the temporary worktree even when Git still holds its initialization lock, then propagate the original error.

Review round 1 (effort 1, general, claude-opus-5-6, 2026-12-27): 2 open bugs, M1 and M2. Fix pass 2 addressed both findings. Findings are in `review/round-1/`.

Review round 2 (effort 1, general, claude-opus-5-6, 2026-12-27): M1 and M2 fixed. 1 open bug, M3: a failed hyperfine run still overwrites the tracked `hyperfine-results.json`. Fix pass 3 addressed M3. Findings are in `review/round-2/`.

Review round 3 (effort 1, general, claude-opus-5-6, 2026-12-27): M3 fixed, no new findings. Final counts: 3 bugs fixed, 0 open, 0 wontfix. Disposition: clean. Findings are in `review/round-3/`.

### How to validate

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/benchmark-03-base-checkout.cs` passed all four tests after moving the fixture comment into Design to resolve TWA0053.
- Smoke an isolated copy of `dotnet run --file runfiles/aot-benchmark.cs -- --skip-build` with old Markdown present. Expect no timings with no binaries, with a placeholder binary and no hyperfine, or with `--build-only`. All passed. A stub hyperfine writing CURRENT produced CURRENT in both the report and the published Markdown.
- Smoke M1 with the checkout test above. A slow smudge filter signals during checkout. Cancel CreateAsync while the initialization lock exists. Expect OperationCanceledException, no temporary container and only the fixture's main worktree in `git worktree list --porcelain`. Passed. The earlier wrapper cancelled after checkout and missed the lock.
- Smoke M2 with the isolated script above and a stub hyperfine on PATH. Write PARTIAL to the --export-markdown path and exit 1, then repeat without creating the export and exit 1. Also exit 0 without an export. Expect script exit 1, the hyperfine code in the error, a size report without timings, unchanged `hyperfine-results.md` and no temporary export. All three passed. A successful export returned 0 and published CURRENT.
- Smoke M3 with the same isolated script and a placeholder bench-nuru binary. Seed both exports with OLD. Have the stub write PARTIAL to both --export-markdown and --export-json paths and exit 1. Then exit 0 with only Markdown, then only JSON. Expect script exit 1, both old files unchanged, a size report without timings and no temporary files. Finally write CURRENT to both formats and exit 0. Expect both files updated, CURRENT in the report and no temporary files. All four passed. No repository test file covers this script.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one live task whose store could not be read and 104 unmatched written paths.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Blocked — open M3
- Round 3: Done
