# Take the route parser out of the runtime package

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 685
- 699

## Checklist

- [ ] **RR-parsing-12:** The runtime package ships a route parser that only the frozen MCP server and tests run.
- [ ] **RR-parsing-13:** The generator parses each pattern twice.

## What to do

- **Confirm first:** after task 685 and task 699, only tests call `PatternParser` from the runtime package.
- Move the parser tests to the parsing project. Then remove the `Compile Include` and the `PatternException` JSON registrations.
- Return the syntax tree from the first parse, so that the generator stops parsing twice. Delete `Compiler`, `CompiledRoute` and the
  matchers only if no caller is left.
- One result is that no type is defined in two assemblies, which is what forces most standalone test runs today.

## Findings

### RR-parsing-12

- **Where:** `timewarp-nuru/timewarp-nuru.csproj:91-93`; all of `timewarp-nuru-parsing/`
- **Fix:** delete the MCP server first (RR-hosts-15), then move the parser tests to the parsing project, then remove the `Compile Include` and the `PatternException` JSON registrations.

### RR-parsing-13

- **Where:** `an/generators/extractors/pattern-string-extractor.cs:50-65`; `parsing/compiler/compiler.cs`;
`parsing/runtime/`; `parsing/pattern-parser.cs`
- **Fix:** return the syntax tree from the first parse. Keep `Compiler`, `CompiledRoute` and the matchers while the MCP server and the tests use them.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-parsing-12, RR-parsing-13. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T46 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
