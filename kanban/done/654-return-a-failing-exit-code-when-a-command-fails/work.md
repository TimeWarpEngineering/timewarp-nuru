## Goal (implementer restatement)

Return a failing exit code when a command fails
- **RR-hosts-02:** The search tool reports every failure as success.
- **RR-emit-12:** Fixed runtime code is emitted as strings.
- **RR-x-01:** Samples, the skill and two readmes teach a main program that exits 0 when a command fails.

- Return the result of `RunAsync` in the search tool and in the eleven places that x-01 names. In the search handlers, write errors to stderr and set exit code 1.
- In the same change, move the emitted search and update-check code into `TimeWarp.Nuru` as ordinary methods (emit-12). Today the search command would report every failure as "not installed" once the tool returns 1.
- Add the analyzer rule: a discarded `RunAsync` result in top-level statements is a warning.
- **Done when** a failed search returns 1 with its own message, and the samples build with the new rule on.

## Session

2026-12-27. Verified the twelve entry points. The DevCli example moved to line 462.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T00:32:45Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ad729010-8a14-4428-8bd8-a33bf67a7bad, max-turns 200, artifacts verdict.json — 2026-12-27T00:35:02Z

- Fix pass 2 addresses review M1–M4. Add child-process tests for search failures and missing tools, correct update-check visibility and design notes, document the warning and search failures, and handle both remaining discarded results.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T00:40:58Z

- Fix pass 3 (PR #486, run 52033170654). CI processes runfile directives transitively. Move the mediator namespace override from search-05 to the search directory props so it cannot rename the combined assembly's mediator. Keep the generator-46 assertion unchanged.
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T01:18:19Z

## Spec corrections

- “Return the result of `RunAsync` in the search tool and in the eleven places that x-01 names.” Those sites still apply. To meet “the samples build with the new rule on”, the six 06-testing samples also assert the exit codes of commands run for output checks. Samples treat warnings as errors.
- The standalone search test sets its own TimeWarpMediatorNamespace because the referenced tool already defines the default generated Mediator (CS0436).

## Results

Search now returns exit code 1 and reports failures on stderr, including failed auto-indexing and partial rebuilds. Generated routes delegate search and update checks to TimeWarp.Nuru. Search forwards the installed tool's diagnostic and reserves installation advice for a missing executable. NURU_I002 warns when top-level statements discard a NuruApp.RunAsync result. The entry points and documentation return the code, and the testing samples assert it.

### How to validate

- Smoke — Run `nuru search --cli missing-nuru-cli-654 --query deploy` with a clean index, then run a Nuru app with `--capabilities --search deploy` and its app name absent from PATH.
- Expect — Both return 1 with the missing CLI's name on stderr. The wrapper recommends installation only when `nuru` itself is missing. A successful search with zero hits returns 0.
- Smoke — Compile a top-level `await app.RunAsync(args);` and then add `return` before the await.
- Expect — NURU_I002 appears only for the discarded result.
- `./bin/dev build` passed.
- `./bin/dev test` ran the following files sequentially. After fixes, only failing files were rerun.
  - `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` passed 3 tests, including a missing indexed executable on rebuild.
  - `tests/timewarp-nuru-tests/generator/generator-72-run-async-not-intercepted-diagnostic.cs` passed 8 tests.
  - `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
- Ran the Release search executable with `--capabilities --search deploy` in a temporary HOME with and without a PATH entry for `nuru`. Both returned 1 with the expected distinct diagnostics.
- `./bin/dev verify-samples` passed all 68 sample builds with warnings treated as errors.
- `ganda repo audit --fix` passed 47 checks with zero failures after fitting the skill provenance note within the line cap. Nonblocking reports covered another live task, a task store read and unmatched written paths.

#### Fix pass 2

- Smoke — Run the search-05 child process with an empty PATH directory, then with an executable `nuru` shell stub that writes `search index unavailable` to stderr and exits 1.
- Expect — Both return 1. Only the missing tool gets installation advice. The stub case emits exactly its diagnostic. This Unix shell test skips Windows.
- `./bin/dev build` passed.
- `./bin/dev test` ran the following files in order. Only search-05 and routing-41 needed a rerun.
  - `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` passed 4 tests after removing a task number from a comment (TWA0054).
  - `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed 3 tests.
  - `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed 6 tests.
  - `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` passed 3 tests with 2 existing task 497 skips after renaming a lambda parameter to `runResult` (TWA0023).
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered a task store read failure and 104 unmatched written paths.

#### Fix pass 3

- Smoke — Check the search and CI directory props with the mediator generator package props. Expect the search namespace only in standalone search tests. A temporary MSBuild probe confirmed `TimeWarp.Nuru.Tests.Search.Generated` for search and `TimeWarp.Mediator.Generated` for CI. No test runfile still sets the namespace.
- `./bin/dev build` passed.
- `./bin/dev test` ran both files sequentially.
  - `tests/timewarp-nuru-search-tests/search-05-search-query-output.cs` passed 4 tests.
  - `tests/timewarp-nuru-tests/generator/generator-46-generated-mediator.cs` initially failed standalone compilation on TWA0023. After renaming the lambda parameter to `serviceCollection`, the single-file rerun passed all 7 tests including `Should_resolve_generated_mediator_type`.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 warnings.
- Expect CI's combined `test-multi` job to resolve the default mediator type. This pass ran the targeted tests only.

### Review disposition

- Clean after 3 rounds (roster `general`). M1, M2, M3 (suggestions) and M4 (nit) are fixed. No finding is open or wontfix.
- Round 3 reviewed fix pass 3 (the red `test-multi` job) and raised no finding. CI had not yet run on that commit.
- Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/round-2/merged.md`, `review/round-3/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
- Round 3: Done
