# Keep key bindings in one table

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 658

## Checklist

- [ ] **RR-repl-11:** Constructed: key-bindings does not list a custom profile.
- [ ] **RR-repl-15:** Every key binding is written twice.
- [ ] **RR-repl-18:** ReplOptions accepts any object as a key binding profile.

## What to do

- One table of profile, chord and action. Listing a custom profile then works. Type `KeyBindingProfile` as the interface.

## Findings

### RR-repl-11

- **Where:** `repl/repl-commands.cs:80-150`; `repl/repl-session.cs:213-220`; `repl/key-bindings/key-binding-catalog.cs:97-113`
- **Fix:** list the resolved profile's own bindings. RR-repl-15 makes that possible.

### RR-repl-15

- **Where:** `repl/key-bindings/default-key-binding-profile.cs`; `emacs-key-binding-profile.cs`; `vi-key-binding-profile.cs`;
`vscode-key-binding-profile.cs`; `key-binding-catalog.assignments.cs`;
`tests/timewarp-nuru-tests/repl/repl-47-key-binding-catalog.cs`
- **Fix:** one table of profile, chord and action name. Profiles get their handlers through the existing `KeyBindingActionRegistry`. The listing
  reads the same table, for custom profiles too, which fixes RR-repl-11. The parity test goes away.

### RR-repl-18

- **Where:** `options/repl-options.cs:70-72`; `repl/key-bindings/key-binding-config-loader.cs:182-198`
- **Fix:** type the property as `IKeyBindingProfile?`. Replace the name with an enum of the four built-in profiles, or keep only the instance.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T50 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
