## Session

- Implement-fix-2, task 661, 2026-12-28. Addressed M1 through M4.

- Implementation: task 661, 2026-12-28
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:56:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session a97883a8-72ee-4783-9c93-b0c612e05bd4, max-turns 120, artifacts verdict.json — 2026-12-27T18:59:19Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T19:06:33Z

## Goal (implementer restatement)

Give behaviors and services the right dependencies
- **RR-emit-03:** Behaviors live for the process but resolve their services as if they lived for one command.
- **RR-gen-model-05:** Constructed: framework types are recognized by the start of their name.
- **RR-parsing-11:** Constructed: a service that takes IOptionsMonitor<T> passes validation and receives null.
- Resolve behaviors from the app's provider, not with command scope.
- Compare framework types by full name, not by the start of the name.
- A service that takes `IOptionsMonitor<T>` or `IOptionsSnapshot<T>` gets a diagnostic, not null.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

- Fix M1 to M4 from round 1. Preserve configuration keys and validators, bind options on first use, own nested transient dependencies, and remove redundant validation.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

Task 660 moved lazy behaviors into app state. The initializer still combined registrations from all apps and used command resolution. The framework prefix checks and options exemptions were also present.

## Results

Each app now initializes its own behaviors using its runtime root provider or generated app fields and process-lifetime resolvers. A scoped dependency survives isolated commands and is disposed with the app. Framework matching preserves IConfigurationRoot and ILoggerFactory while requiring registrations for similarly named types. Generated service and behavior constructors bind IOptions<T> on first use with the same configuration keys and validators as handlers. Missing monitor or snapshot registrations produce diagnostics. App disposal releases nested transient dependencies once, and each synchronous problem render releases its own transient graph.

### How to validate

- Smoke with `./bin/dev build` — passed after fixing analyzer formatting and comment placement.
- Run `./bin/dev test tests/timewarp-nuru-tests/configuration/configuration-01-validate-on-start.cs tests/timewarp-nuru-tests/generator/generator-15b-runtime-di-lifetimes.cs tests/timewarp-nuru-tests/generator/generator-56-problem-renderer.cs tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs`. The first two files passed on a targeted rerun after correcting fixture names, null checks and terminal injection.
- `configuration-01-validate-on-start.cs` — 6 passed. Expect health and version to succeed with an invalid port and the service route to throw OptionsValidationException.
- `generator-15b-runtime-di-lifetimes.cs` — 4 passed. Expect both DI modes to keep nested transient dependencies alive across isolated calls and dispose them once per app.
- `generator-56-problem-renderer.cs` — 9 passed. Expect generated transient problem rendering to dispose its own scope.
- `generator-67-delegate-handler-service-resolution.cs` — 13 passed. Expect distinct configuration keys and validators for the two constructors, and NURU051 for unsupported options interfaces and similarly named framework types.
- `ganda repo audit --fix` — 48 passed, 0 failed. Warnings covered a live task store read failure and 32 unmatched paths.

### Review

- Round 1 (effort 2, axis `general`) on `cc610b5af`: 3 bugs and 1 suggestion open (M1 to M4), 1 constructed nit `wontfix` (M5). A fix pass was needed. The findings are in `review/round-1/`.
- Round 2 (effort 2, axis `general`) on `249ca8dc9`: M1 to M4 `fixed`. No open findings.
- Disposition: `accepted-exceptions`. Final counts: 3 bugs and 1 suggestion `fixed`, 3 nits `wontfix`. The findings are in `review/round-2/`.
  - M5: constructed trigger. A user type named `IOptions<T>` with no namespace counts as the framework type.
  - M6: constructed trigger. Under runtime DI, a service or behavior that takes `IOptions<T>` fails generation when `T` has two validators. Delegate handlers already had this limit.
  - M7: the Design region of `service-resolver-emitter.cs` does not list service and behavior constructors as users of the shared options binding. The regions of the files that own that path do describe it.
