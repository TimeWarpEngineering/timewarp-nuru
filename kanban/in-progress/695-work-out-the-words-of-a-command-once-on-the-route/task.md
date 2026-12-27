# Work out the words of a command once, on the route

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 659
- 682
- 684

## Checklist

- [ ] **RR-x-06:** The words of a command are worked out again in each place that needs them.
- [ ] **RR-hosts-16:** Constructed: description text in a fluent route becomes part of the MCP tool name.

## What to do

- **Confirm first:** x-06, at the places its corrected text lists.
- Give the route one list of word forms: the main form and each alias, each with its own score. The matcher, overlap check, help,
  completion and tool catalog all read it.
- Name MCP tools from that list (hosts-16). Do not use `PatternParser`, which task 700 removes from the runtime.

## Findings

### RR-x-06

- **Where:** `G/models/route-definition.cs:110`, `:197`, `:218`; `G/emitters/json-args-emitter.helpers.cs:197`;
  `G/emitters/interceptor-emitter.method-body.cs:136`, `:348`; `G/emitters/route-help-emitter.cs:145`;
  `G/emitters/route-matcher-emitter.cs:108`, `:179`, `:193`; `G/nuru-generator.model.cs:205`;
  `source/timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:82-100`.
- **Fix:** one list of word forms on the route, each with its own score. The smaller findings do not wait for it.

### RR-hosts-16

- **Where:** `timewarp-nuru-mcphost/nuru-mcp-tool-catalog.cs:82-100`
- **Fix:** take the literal words from the parsed pattern (`PatternParser`), not from its text.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-x-06. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T41 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
