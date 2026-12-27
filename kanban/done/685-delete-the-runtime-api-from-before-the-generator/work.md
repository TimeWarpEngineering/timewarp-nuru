## Session

- Implementation: 01a2b6a2-2977-7de0-8625-e406e5c5a03c (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T08:46:02Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session c7bcd4b4-ad78-47df-ace7-cdc0f53513d2, max-turns 200, artifacts verdict.json — 2026-12-27T08:48:58Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T08:53:47Z

## Goal (implementer restatement)

Delete the runtime API from before the generator
- **RR-core-01:** Constructed: Path.EntryPointFilePath() returns the path of a Nuru source file.
- **RR-core-02:** Constructed: three public entry points stopped working when the generator took over.
- **RR-core-07:** The runtime route and conversion model from before the generator is still shipped.

- **Confirm first:** core-07. Search the org repositories once more for each type.
- Move any conversion case that no route test covers to a real route. Then delete the registry, `ExecutionStrategy`, the suppress attribute, the unread option members and both compiled route builders.
- Delete the three dead entry points of core-02, `path-extensions.cs` and `app-context-extensions.cs`.
- Keep `BooleanConverter`, the public `HelpOptions` properties, `AddConfiguration` and `CompiledRoute`.


- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-core-07. If it does not hold in the current code, drop that part and say so in `work.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

- Fix pass 2 addressed M1 and M2. Checked the glossary example against IRouteTypeConverter and searched documentation for the removed names. The migration guide already directs readers to AddRepl. Dated history remains unchanged.

- Rechecked the findings against this claim and the detailed RR-core-07 inventory in task 643. The registry had two test callers. The nested builder had no construction site. The interpreter only recognized its type name. No generator read the suppression attribute, and the help and telemetry emitters supply their own values.
- The search across 59 local checkouts of 37 other TimeWarpEngineering repositories found no executable consumers of the removal candidates. Amuru supplies both AppContext members. The Path wrapper captured the file containing its call to EntryPointImpl.
- Routing 23 and 44 cover URI, file, directory and IP conversions. Routing 29 and 30 cover enum, flags, culture and boolean conversion. Routing 17 now exercises required dates and times, invalid inputs and a supplied nullable date. Removed only the two obsolete grants from the regenerated InternalsVisibleTo files.
- The existing URI, filesystem and flags tests failed standalone compilation with TWA0023. Aligned handler and placeholder names with the type names so those routes can provide the registry replacement coverage. CLI option names and assertions are unchanged.

## Results

Removed the obsolete runtime converter registry, compiled route builders, unused options and suppression attribute, broken entry-point extensions, NuruTestContext, AddReplOptions and delegate-based Map overloads. ConfigureHelp retains its null check and uses generator extraction without running the callback at runtime. BooleanConverter, public HelpOptions properties, AddConfiguration and CompiledRoute remain available. Generated routes now cover the missing date and time conversions, and the builder reference and glossary describe the supported APIs. Unreleased lists the breaking removals and migration steps.

### Review disposition

- Rounds: 2, effort 1, roster general.
- Final counts: 0 bugs, 2 suggestions (M1 and M2, both fixed), 0 nits, 0 open.
- Disposition: clean.
- Records: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

### How to validate

- Smoke — Run `./bin/dev build`, then `./bin/dev test tests/timewarp-nuru-tests/routing/routing-{17,23,29,30,44}-*.cs`.
- Expect — Valid dates, nullable dates and times reach the handler. Invalid dates and times exit with code 1 and report the input. URI, filesystem, IP, enum, boolean and invariant culture binding tests pass.
- `./bin/dev build` passed with zero warnings and errors on implementation and fix pass 2.
- Fix pass 2 — `./bin/dev test tests/timewarp-nuru-tests/routing/routing-{17-additional,23-uri,29-enum,30-invariant,44-endpoint}-*.cs` passed all five conversion files. Counts below apply to both runs except the unrelated group alias file, which ran only during implementation.
- `./bin/dev test` ran the six files above sequentially. After the TWA0023 fixes, `./bin/dev test tests/timewarp-nuru-tests/routing/routing-{17-additional,23-uri,29-enum}-*.cs` passed all edited files.
- `routing-17-additional-primitive-types.cs` passed 19 tests.
- `routing-23-uri-fileinfo-directoryinfo.cs` passed 18 tests.
- `routing-29-enum-undefined-values.cs` passed 15 tests.
- `routing-29-multiword-group-alias.cs` passed 3 tests.
- `routing-30-invariant-culture-binding.cs` passed 15 tests.
- `routing-44-endpoint-file-directory-ip.cs` passed 9 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. It shrank the suppression baseline. Warnings covered one live task unavailable to the store check and 103 unmatched written paths.
- Fix pass 2 — `ganda repo audit --fix` passed 48 checks with the same two warnings after shortening the glossary example to meet the 668-line limit.
