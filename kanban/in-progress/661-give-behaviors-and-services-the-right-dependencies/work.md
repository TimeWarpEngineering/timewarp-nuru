## Session

- Implementation: task 661, 2026-12-28
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T18:56:18Z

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

## Notes

Task 660 moved lazy behaviors into app state. The initializer still combined registrations from all apps and used command resolution. The framework prefix checks and options exemptions were also present.

## Results

Each app now initializes its own behaviors using its runtime root provider or generated app fields and process-lifetime resolvers. A scoped dependency survives isolated commands and is disposed with the app. Framework matching preserves IConfigurationRoot and ILoggerFactory while requiring registrations for similarly named types. Generated constructors bind IOptions<T> from configuration and report missing monitor or snapshot registrations.

### How to validate

- Smoke with `./bin/dev build` — passed after fixing naming and brace diagnostics.
- Run `./bin/dev test tests/timewarp-nuru-tests/generator/generator-15b-runtime-di-lifetimes.cs tests/timewarp-nuru-tests/generator/generator-67-delegate-handler-service-resolution.cs` in sequence. The changed files passed on individual reruns.
- `generator-15b-runtime-di-lifetimes.cs` — 4 passed after correcting a parameter name. Expect both DI modes to keep a scoped behavior dependency alive across calls and dispose it with its app.
- `generator-67-delegate-handler-service-resolution.cs` — 13 passed after using an interface for the test service. Expect NURU051 for the two unsupported options interfaces, IConfigurationSection and ILoggerProvider. Expect both service and behavior constructors to compile with a bound IOptions<T> field.
- `ganda repo audit --fix` — 48 passed, 0 failed. Warnings covered a live task store read failure and 32 unmatched written paths.
