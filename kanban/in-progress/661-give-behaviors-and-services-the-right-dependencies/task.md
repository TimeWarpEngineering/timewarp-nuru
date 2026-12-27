# Give behaviors and services the right dependencies

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 660

## Checklist

- [ ] **RR-emit-03:** Behaviors live for the process but resolve their services as if they lived for one command.
- [ ] **RR-gen-model-05:** Constructed: framework types are recognized by the start of their name.
- [ ] **RR-parsing-11:** Constructed: a service that takes IOptionsMonitor<T> passes validation and receives null.

## What to do

- Resolve behaviors from the app's provider, not with command scope.
- Compare framework types by full name, not by the start of the name.
- A service that takes `IOptionsMonitor<T>` or `IOptionsSnapshot<T>` gets a diagnostic, not null.

## Findings

### RR-emit-03

- **Where:** `emitters/behavior-emitter.cs:280-315`
- **Fix:** under runtime DI, resolve behaviors from the app's provider. Under source-gen DI, use
  `ProcessInit` and the `__fw_*` fields. RR-emit-09 is the wider fix.

### RR-gen-model-05

- **Where:** `models/framework-services.cs:40-47`, `:99-122`; also decides at `an/validation/service-validator.cs:244`
- **Fix:** compare the full name up to `<`, as `LoggerExpressions` does. Delete the `ILogger` branch of `GetInitExpression`: its one caller
  sends logging types to `LoggerExpressions` first. Delete the `IOptionsSnapshot` and `IOptionsMonitor` tests, which the `IOptions` prefix
  already covers, together with the null they lead to (RR-parsing-11).

### RR-parsing-11

- **Where:** `an/validation/service-validator.cs:250`, `:12-14`; `an/validation/service-validator.type-helpers.cs:22-34`
- **Fix:** use `IsBoundOptionsType` here too. The Design region names behavior constructors as a second exception, and gives
  no reason for it.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T9 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
