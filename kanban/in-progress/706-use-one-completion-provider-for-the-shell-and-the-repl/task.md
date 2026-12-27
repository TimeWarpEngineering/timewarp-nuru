# Use one completion provider for the shell and the REPL

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 659

## Checklist

- [ ] **RR-repl-14:** Shell and REPL completion are two systems, and only one sees registered sources.

## What to do

- The REPL then also sees registered completion sources. Delete the second emitted method.

## Findings

### RR-repl-14

- **Where:** `repl/irepl-route-provider.cs:13-20`; `completion/ishell-completion-provider.cs`;
`completion/completion/dynamic-completion-handler.cs:90-119`; `samples/fluent/11-completion/fluent-completion.cs:66-73`
- **Fix:** one provider and one handler for both. Delete the second emitted method.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T52 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
