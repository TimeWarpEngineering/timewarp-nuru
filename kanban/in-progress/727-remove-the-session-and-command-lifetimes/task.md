# Remove the session and command lifetimes

## Description

The repository review found the problems below. This task fixes them together.

## Decisions

- No. The session and command lifetimes are removed.

## Checklist

- [ ] **RR-core-04:** Constructed: under runtime DI, session and command services are also tracked by the container, so they are disposed too often or kept too long.
- [ ] **RR-emit-08:** Constructed: one service that throws on dispose leaves the REPL command scope half closed.

## What to do

- **If removed:** delete the two caches, the construction provider, the registrations and the emitter paths. The REPL keeps its scope for
  `AddScoped`. emit-08 closes with it.
- **If kept:** map the command lifetime to `AddScoped` with a scope for every run, and give the session its own scope. Then dispose every
  service even when one throws (emit-08).
- task 660 edits the same emitters. If both are planned, do this one first.

## Findings

### RR-core-04

- **Where:** `dependency-injection/nuru-service-collection-extensions.cs:91-99`, `:201-209`, `:293-300`,
`:312-319`; `dependency-injection/nuru-command-lease.cs:121-163`;
`dependency-injection/nuru-construction-provider.cs:39-52`
- **Fix:** first decide whether these two lifetimes are still wanted, since no org repo uses them. If not, delete
  the two caches, the construction provider, the registrations and the emitter paths. The lease keeps its scope for
  `AddScoped` in the REPL. If so, stop handing the instance to the container
  from a transient factory: map the command lifetime to `AddScoped` with a scope for every run, and give the
  session its own `IServiceScope`. Then the caches and the reflection can go.

### RR-emit-08

- **Where:** `emitters/interceptor-emitter.scopes-and-runtime-di.cs:62-76`, `:102-108`
- **Fix:** take the list, clear the fields and flag first, then dispose every item and rethrow the
  collected errors.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T76 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
