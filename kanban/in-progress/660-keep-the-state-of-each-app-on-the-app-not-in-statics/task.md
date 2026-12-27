# Keep the state of each app on the app, not in statics

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 727

## Decisions

- No. The session and command lifetimes are removed.

## Checklist

- [ ] **RR-emit-02:** State that belongs to one app lives in process statics, and a new app resets only part of it.
- [ ] **RR-emit-13:** Evidence gap: no rule says who disposes singletons.

## What to do

- Move the service provider, behaviors and logger factory from process statics to an object on the `NuruApp`.
- Write the rule for who disposes singletons in the services Design region (emit-13), and make that object the owner.
- **Done when** two runtime DI apps with different terminals, built in one process, each use their own.

## Findings

### RR-emit-02

- **Where:** `emitters/interceptor-emitter.scopes-and-runtime-di.cs:193-263`;
`emitters/interceptor-emitter.services.cs:25-27`, `:281`; `EmitLoggingBehaviorResets`
- **Fix:** hold the provider, behaviors and logger factory on an object attached to the `NuruApp`
  instance. The smaller step is to clear all three where the source-gen services are cleared, and to
  refresh the logger factory on every run.

### RR-emit-13

- **Where:** `emitters/interceptor-emitter.services.cs`;
`emitters/interceptor-emitter.scopes-and-runtime-di.cs:193-263`
- **Fix:** state the rule in the services Design region. If singletons should be disposed, the per-app object
  in RR-emit-02 is the owner.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T8 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
