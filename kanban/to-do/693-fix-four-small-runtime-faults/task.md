# Fix four small runtime faults

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-core-03:** Constructed: the exclusive gate belongs to an app, but the record of who holds it does not.
- [ ] **RR-core-05:** Constructed: an ordinary enum accepts a comma-separated list and binds a different member.
- [ ] **RR-core-06:** Constructed: SafeExceptionConverter does not cover the exception types that need it.
- [ ] **RR-core-09:** Evidence gap: the "commands invoked" counter leaves out failed commands.

## What to do

- Remember which app's exclusive gate a call holds, not only that it holds one.
- Reject a comma list for an enum without `[Flags]`.
- Let `SafeExceptionConverter` accept derived exception types.
- Count a command before it runs, so that "commands invoked" includes failures. No source says which was meant. Record the choice in the
  Design region.

## Findings

### RR-core-03

- **Where:** `invocation/nuru-exclusive-lease.cs:35-45`; `invocation/nuru-call-context.cs:66`, `:74-77`;
`nuru-app.cs:126-134`; `nuru-app.invocation.cs:60-70`
- **Fix:** hold the set of gates already taken in place of the `bool`, and have a new context inherit it from
  the current one when a nested call starts.

### RR-core-05

- **Where:** `type-conversion/converters/enum-type-converter.cs:39-56`;
`type-conversion/default-type-converters.cs:221-236`
- **Fix:** reject a value that contains `,` when the enum has no `[Flags]`.

### RR-core-06

- **Where:** `serialization/safe-exception-converter.cs:18`; `serialization/nuru-json-serializer-context.cs:17-24`
- **Fix:** override `CanConvert` with `typeof(Exception).IsAssignableFrom(typeToConvert)`. Or, if no handler should
  return an exception, delete the converter and the exception and parse-error registrations.

### RR-core-09

- **Where:** `telemetry/telemetry-behavior.cs:22-23`, `:44`, `:56-58`
- **Fix:** increment the counter before `proceed()`. If success-only is intended, rename it and say so in the Design
  region.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T39 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
