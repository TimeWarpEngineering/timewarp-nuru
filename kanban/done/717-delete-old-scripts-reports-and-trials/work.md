## Session

- Implementation on 2026-12-27 in the task 717 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T14:20:51Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d084b073-eca7-4189-a830-9446b5a58d28, max-turns 200, artifacts verdict.json — 2026-12-27T14:23:20Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:26:41Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:36:05Z
- Conflict: ci found origin/master (69140e253) conflicting in source/timewarp-nuru-parsing/internals-visible-to.g.cs, source/timewarp-nuru/internals-visible-to.g.cs; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T14:30:01Z

## Goal (implementer restatement)

Delete old scripts, reports and trials.

- Confirm first: surface-12, from the list in its row of `disposition.md`.
- RR-surface-12: Old scripts, reports and trials can go.
- Delete `.agent/workspace/`.
- Delete the five `tests/scripts/run-*.cs`.
- Delete `tests/scripts/test-mcp-server.cs`.
- Delete `tests/test-apps/timewarp-nuru-testapp-delegates/`.
- Delete `spikes/roslynk-cli/`.
- Keep `benchmark-daemon-concurrency.cs` and `tests/test-apps/Directory.Build.props`.
- Move the glossary terms that still hold from `documentation/developer/reference/glossary.md` and `documentation/developer/ubiquitous-language.md` to the root `glossary.md`, and change the links.
- Read the test plans (`tests/**/*-test-plan*.md`) before deciding on them.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- If it does not hold in the current code, drop that part and say so in `work.md`.
- Change only what this card names. Stop before a release.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
- Round 3: Done
## Notes

- Checked task 643's RR-surface-12 disposition and challenge against this checkout and snapshot 1bd08a7dd. The MCP runner, server script and MCP plan were already removed. The four remaining run scripts only forward to `tests/ci-tests/run-ci-tests.cs`.
- The 36 workspace reports are historical. The solution commented out the delegates project and no build or workflow uses the Roslynk trial. Removed their stale references and only the five obsolete assembly grants from each generated list. Regeneration also showed unrelated changes to other assembly names, which are outside this card.
- Kept the concurrency benchmark cited by `served-apps.md` and the repository marker used by `routing-33b-json-args-stdin-and-defaults.cs`.
- Read the three plans and their overview before removal. All 87 named lexer cases exist in executable tests. Parser 13 now checks the numeric identifier case marked failing, and parser 09 covers the separator. Routing 06 covers repeated options and later tests cover binding beyond the plan's range. The overview linked these obsolete inventories and directed readers to the missing Jaribu runner. No executable test cases were removed.
- Consolidated route syntax, tokenization, matching and binding terms. The old runtime registry and execution models no longer describe generated dispatch. Checked all six developer glossary links and searched tracked files outside kanban for stale references.
- Fixed M1 and M2 in the root glossary. Checked the adjacent `RouteMatcher` entry against `CompiledRoute.Segments` and `OptionMatcher` inheritance.

## Results

Removed obsolete test wrappers, workspace reports, the unused delegates app, the Roslynk trial and the outdated test plans. Consolidated current terminology in the root glossary and updated the developer links. The CI runner, concurrency benchmark, test discovery marker and executable coverage remain in place.

### How to validate

- Smoke — Follow the glossary links from the developer overview, guides, reference and design pages. Check the remaining scripts and test-apps marker.
- Expect — All six links resolve to the root glossary. The benchmark and `tests/test-apps/Directory.Build.props` remain. No retired assembly receives access to internals.
- `./bin/dev build` passed.
- `./bin/dev test` ran both files in order in one invocation.
  - `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed.
  - `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed.
- `ganda repo audit --fix` passed 48 checks with no failures. Two warnings remained. The task store read failed for one live task (`task-live-dead-end`) and `written-paths` reported 84 unmatched paths.
- Fix pass smoke — Compare the glossary with `Token`, `PatternParser.Parse`, `CompiledRoute.Segments` and `PatternStringExtractor.ExtractSegmentsWithErrors`.
- Expect — The token kind is `RouteTokenType`. The public parser returns ordered matchers in a `CompiledRoute`. The generator converts syntax nodes to `SegmentDefinition` records. All three entries matched the source.
- Fix pass `./bin/dev build` passed. No test files changed or were named in either finding.
- Fix pass `ganda repo audit --fix` passed 48 checks with zero failures and the same two warnings.

### CI conflict resolution

- Integrated `origin/master` at `14bddfc5d`. Task 715 replaced both generated friend lists with a single test assembly grant in each project. Keeping both deletions also removes every obsolete grant targeted by task 717.
- Smoke — Inspect `internals-visible-to.cs` in the runtime and parsing projects and check for generated lists.
- Expect — Each grants only `TimeWarp.Nuru.Tests` access. Both generated lists are absent. Verified against the staged tree.
- `./bin/dev build` passed.
- `./bin/dev test` ran the following files in order in one invocation.
  - `tests/timewarp-nuru-tests/generator/generator-65-check-updates-consumer-no-ivt.cs` passed all 3 tests.
  - `tests/timewarp-nuru-tests/generator/generator-75-consumer-surface-no-ivt.cs` passed all 6 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering task 716 landing, one unreadable live task and 84 unmatched paths.

### Review disposition

- Disposition: `accepted-exceptions`. Three rounds, roster `general` (effort 3, then effort 1).
- Final counts: 0 open, 2 fixed (M1 suggestion, M2 nit), 1 wontfix (M3 nit).
- M3: the `CompiledRoute` glossary entry does not mention that a `--` separator produces no matcher. Accepted because the glossary does not call the separator a segment, and `compiler.cs` states the rule in its Design region.
- Round 3 reviewed the merge of `origin/master` (`59b3c1389`) and raised no new findings. The only resolved conflicts are the two generated friend lists, both deleted as on master.
- Files: `review/review-framework.md`, `review/round-3/merged.md` and `review/disposition.md`.
