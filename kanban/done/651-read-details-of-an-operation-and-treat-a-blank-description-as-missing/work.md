## Goal (implementer restatement)

- Read `Details` of an operation, and treat a blank `Description` as missing
- The eight operation catalog types are deleted.
- Nuru shows `Details` in CLI help and in MCP tool descriptions.
- **RR-core-04:** `Details` promises CLI and MCP text that no CLI or MCP host reads.
- **RR-core-05:** `Description` is the only text member without the blank rule.
- **RR-core-01:** The operation catalog types have no producer and no consumer.
- Read `Details` from `[Operation]` and use it for CLI long help and the MCP tool description. Today it is dropped without a diagnostic.
- Treat a blank `Description` as missing in `operation-endpoint-extractor.cs:94`, as the architecture generators do.
- Add a generator test whose `[Operation]` sets every named argument and checks that each one reaches the output.
- If TimeWarpEngineering/timewarp-contracts#026 goes ahead, reword the three mentions of `CliOperationBinding`: `operation-endpoint-extractor.cs:18`, `nuru-cli-binding-attribute.cs:6`, and `documentation/user/features/neutral-contracts.md:101`.
- Keep architecture's TWA0035, which already reports a blank description on routed requests.
- Check that each place still looks as described before changing it. The review read snapshot c7ae2f169.
- Change only what this card names. Stop before a release.

## Session

- Implementation under ganda task work 651, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T23:28:40Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 4d1da353-93b6-479e-b2f0-ca35099dd36f, max-turns 80, artifacts verdict.json — 2026-12-26T23:31:03Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-26T23:35:38Z

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

- TimeWarp.Contracts task 026 merged in PR #24. It deleted the eight catalog types upstream. Nuru referenced CliOperationBinding only in the three comments and documentation passages named on this card.
- Roslyn reads named arguments without executing setters. The extractor normalizes blank operation text but preserves the explicit empty NuruRoute description override. Architecture's TWA0035 stays unchanged.
- The first build reported TWA0053. Moved the explanation of the blank rule into the extractor's Design region.
- TWA0023 required type-based names in the CLI test and existing MCP test lambdas. Renamed those variables and reran both files.

## Results

Nuru now preserves operation Details in the generated capabilities catalog. Route help and MCP tool descriptions show the summary followed by the full text, including line breaks. Command lists keep the short summary. Blank operation descriptions and details count as missing. The documentation and generator comments no longer refer to the deleted Contracts binding type.

### How to validate

- Smoke with an operation that sets Description, Details, Group and Title. Run `--help`, then the operation with `--help`, and inspect the generated capabilities and MCP tool.
- Expect a short summary in the list, multiline details in long help and the tool description, and unchanged title and group metadata. Whitespace-only text should be absent.
- `./bin/dev build` passed with zero warnings and errors.
- `./bin/dev test tests/timewarp-nuru-tests/generator/generator-59-referenced-operation-endpoints.cs tests/timewarp-nuru-tests/auto/operation-endpoint-derivation-groups.cs tests/timewarp-nuru-mcphost-tests/mcphost-01b-tools-protocol.cs` ran the files in order. The two files affected by TWA0023 passed on the targeted rerun.
- `generator-59-referenced-operation-endpoints.cs` passed 9/9.
- `operation-endpoint-derivation-groups.cs` passed 11/11.
- `mcphost-01b-tools-protocol.cs` passed 10/10.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one live task the store could not read and 104 unmatched written paths.

#### Round 1 fixes

- Smoke with a single default route that declares a summary and multiline Details without parameters, options or examples. Run `--help`.
- Expect both texts on the root page, preserved indentation and no Commands section.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/help/help-11-root-default-route-parameters.cs` passed 7/7.
- `ganda repo audit --fix` passed 48 checks with zero failures. The same warnings remain for one unreadable live task and 104 unmatched paths.

### Review

- Round 1, effort 1, roster `general`: 0 bugs, 3 suggestions open (M1 to M3). The restatement matches the task, so there is no misread.
- Disposition: M1 added the default-route regression test. M2 placed Details after Title and updated the four Design regions. M3 updated the three references and the changelog. Findings are in `review/round-1/`.
- Round 2, effort 1, roster `general`: M1, M2 and M3 are fixed, with no new findings. Final counts: 0 bugs, 3 suggestions fixed, 0 open, 0 wontfix. Disposition: `clean`. Findings are in `review/round-2/`.
