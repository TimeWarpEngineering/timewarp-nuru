# Read `Details` of an operation, and treat a blank `Description` as missing

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- The eight operation catalog types are deleted.
- Nuru shows `Details` in CLI help and in MCP tool descriptions.

## Checklist

- [ ] **RR-core-04:** `Details` promises CLI and MCP text that no CLI or MCP host reads.
- [ ] **RR-core-05:** `Description` is the only text member without the blank rule.
- [ ] **RR-core-01:** The operation catalog types have no producer and no consumer.

## What to do

- Read `Details` from `[Operation]` and use it for CLI long help and the MCP tool description. Today it is dropped without a
  diagnostic.
- Treat a blank `Description` as missing in `operation-endpoint-extractor.cs:94`, as the architecture generators do.
- Add a generator test whose `[Operation]` sets every named argument and checks that each one reaches the output.
- If TimeWarpEngineering/timewarp-contracts#026 goes ahead, reword the three mentions of `CliOperationBinding`: `operation-endpoint-extractor.cs:18`,
  `nuru-cli-binding-attribute.cs:6`, and `documentation/user/features/neutral-contracts.md:101`.

Keep architecture's TWA0035, which already reports a blank description on routed requests.

## Findings

### RR-core-04

- **Where:** `source/timewarp-contracts/operation-attribute.cs:8`,
  `source/timewarp-contracts/operation-descriptor.cs:10-11`, `source/timewarp-contracts/readme.md:19`
- **Fix:** Nuru reads `Details` for route help and the MCP tool description. That work belongs in timewarp-nuru.
  If Nuru declines, narrow the Design region and the readme here to OpenAPI.

### RR-core-05

- **Where:** `source/timewarp-contracts/operation-attribute.cs:37`; compare `:39-55`
- **Fix:** Give `Description` the same setter, and state one blank rule for all four members in the Design region.

### RR-core-01


## Constraints

- Check that each place still looks as described before changing it. The review read snapshot c7ae2f169.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T11 of the repository review in TimeWarpEngineering/timewarp-contracts#024. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
