# Stop dropping arguments that the user typed

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-surface-01:** Every Nuru app silently discards some arguments, even with no configuration.
- [ ] **RR-gen-model-03:** Constructed: a class in a referenced library gets an empty configuration, with no warning.

## What to do

- First let `HasConfiguration` also come from the constructor dependencies in the model, so that a service in a referenced library
  counts (gen-model-03).
- Then emit the removal of configuration arguments only for an app that has configuration (surface-01). Keep the rewrite of a declared
  `--name:value`. Delete the slash form in all apps, so that a Linux path is never read as a setting.
- **Done when** the argument table in the surface-01 text passes as test cases, and the random-argument test no longer rewrites its
  input to avoid this.

## Findings

### RR-surface-01

- **Where:** `emitters/json-args-emitter.cs:122-172`; `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs:36-37`; `:153`;
`tests/timewarp-nuru-tests/routing/routing-37-unknown-options.cs:9-11`
- **Fix:** emit the removal only when the app has configuration. Keep the rewrite of a declared `--name:value`. Delete the slash form in all
  apps: `documentation/user/features/configuration.md:83-98` describes only the `--Section:Key=value` form. In an app with configuration,
  consider dropping only names that contain `:`, so that `--dry-rnu=true` is still an unknown option.

### RR-gen-model-03

- **Where:** `locators/add-configuration-locator.cs:5-21`, `:40-53`, `:226-249`; `emitters/interceptor-emitter.method-body.cs:69-80`
- **Fix:** also decide from the model. `ServiceDefinition`, `HandlerDefinition` and `BehaviorDefinition` already list the constructor
  dependencies by type, wherever the class is declared. Set `HasConfiguration` when one of them is a configuration type. The syntax search
  is then needed only for types that runtime DI or the mediator builds unseen.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T1 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
