# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: e614cb0b00c6655c83f8cfea019e585b49263c99..ea07cf0acf76606993983092fa19fd1b99e3d6a9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs:86

Violation. The change breaks two existing tests that the recorded results do not mention. Trigger (produced): Should_inject_iconfiguration passes the flat override --MyKey=MyValue (line 86) and Should_inject_multiple_options_and_configuration passes --Environment=Production (line 133). Flat overrides are now unknown options, so both exit 1 where the tests expect 0. Checked with one targeted command, to confirm the suspected break: NoWarn=TWA0023 dotnet run tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs gave 3 passed, 2 failed. Impact: both apps call AddConfiguration, so I expect the same failures in the CI assembly. Fix: use hierarchical keys, for example --Test:MyKey=MyValue read as configuration["Test:MyKey"], and do the same for Environment. Say in Results that flat overrides were dropped on purpose. Recurrence: run every test file that passes an override-shaped argument, and list it in How to validate.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs:313

Violation. Should_apply_a_configuration_override_and_keep_it_on_a_raw_route now fails. Trigger (produced): tail --lines=40 on a raw catch-all in an app with AddConfiguration. RouteTokenOrConfig returns a token with no colon as a route token, so it never reaches __configArgList and configuration["lines"] is null. Checked with one targeted command, to confirm the suspected break: NoWarn=TWA0023 dotnet run tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs gave 17 passed, 1 failed, expected "--lines=40 cfg:40" but was "--lines=40 cfg:unset". Impact: I expect the CI assembly to fail too, and the raw-route contract from task 602 has changed without being recorded. Fix: test with a hierarchical override such as --Tail:Lines=40 that reaches both the handler and configuration, and add a case showing that a flat --lines=40 reaches only the handler. The file also fails TWA0023 when run standalone, at line 218 (options) and line 307 (config). Those names predate this change, but rename them so the file runs. Recurrence: the corrected test.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs:96

Violation. Three tests still expect an app without configuration to drop --Section:Key=value silently, which is the behavior this task removes: Should_filter_configuration_override_with_colon (line 96), Should_filter_only_double_dash_config_overrides (line 144) and Should_filter_nested_config_override (line 193). Trigger (produced): running the file alone, which the repo instructions document. Checked with one targeted command, to confirm the suspected break: dotnet run tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs gave 8 passed, 3 failed, each with exit 1 where 0 is expected. I expect the CI assembly to hide this, because the syntax locator sets configuration for the whole compilation there. Impact: a single-file run is red and the tests state the old contract. Fix: add AddConfiguration() to those three apps. Keep the no-configuration rejection as a generator-level or standalone-only check, because the flag is shared in the CI assembly. Recurrence: that check.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/features/routing.md:392

Opportunity, documentation drift. Shipped docs still describe the removed behavior. Trigger (produced): a user or agent follows them and gets an unknown option, or a setting that is not applied. Places: routing.md:365, 378 and 392 say any --key=value or --key:value is a configuration override. documentation/user/guides/migrating-from-system-commandline.md:236-242 says the same for undeclared names and says every /name=value is removed. Lines 247-249 of that guide say an undeclared --alias=value is read as configuration, and lines 376-380 repeat the undeclared and slash rules. skills/tw-nuru-migrate-system-commandline/SKILL.md:199-203 repeats the slash and alias rules. changelog.md has no Unreleased entry for this breaking change. Fix: state one rule everywhere. Before --, only an undeclared --Section:Key=value is an override, and only in an app that has configuration. Flat undeclared options are errors where the route does not take them, and slash tokens are ordinary values. Add a changelog entry that covers flat and slash overrides no longer working and configuration detected in referenced constructors. Recurrence: none structural; keep the rule in one place and link to it.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/nuru-generator.model.cs:133

Opportunity. ConstructorsUseConfiguration has three branches (services, endpoint handlers, behaviors), but the only new test covers a referenced service that takes IConfiguration. Trigger (produced): a later change to the handler or behavior branch, or to the IOptions<T> match, would break detection with no failing test. Task 643 measured the referenced endpoint handler case (NuruEndpointAssembly with UseDirectInvoke) as broken, and Results claims handlers and behaviors work. Impact: that claim has no recorded evidence. Fix: in generator-52, use the new library parameter to add a referenced endpoint handler through NuruEndpointAssembly and UseDirectInvoke, and a referenced behavior, with one of them taking IOptions<T>. Assert the full configuration marker in each. Recurrence: those tests.

### M6 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/locators/add-configuration-locator.cs:6

Opportunity. Design comments no longer match the code. add-configuration-locator.cs:6-9 says HasConfiguration is compilation-scoped and every app in a multi-app compilation shares the flag, but the model now also sets it per app from constructor dependencies. json-args-emitter.cs:13-14 explains __rawRouteArgs by saying `--key=value` would otherwise be filtered, but only --Section:Key=value is now. interceptor-emitter.method-body.cs:14-16 says a declared `--name=value` must be kept from configuration, and names only AddConfiguration() or a handler as the reason full sources are built. Trigger (produced): the next reader takes these regions as intent. Impact: wrong stated scope for the flag and the filter. Fix: update the three regions to say the locator's result is compilation-wide, the model adds per-app detection, and only hierarchical overrides are filtered. Recurrence: none structural.

## Reviewer summary

Round 1 needs a fix pass. The generator change does what the card asks, but it breaks six existing tests in three files that the recorded validation did not run, and the user docs still describe the old behavior.

The source reads correctly. Only an app with configuration removes arguments, and only the --Section:Key=value form. The slash form is gone, declared --name:value options still bind, and constructors in a referenced assembly now turn configuration on through the model. The surface-01 table is covered by tests, and the fuzz walk keeps only its stdin guard. The implementer's restatement matches the task, so there is no misread.

I ran three single test files, each to check one suspected bug. No full build, full test run or audit was run.
- generator-13-ioptions-parameter-injection.cs: 2 of 5 failed. It passes flat overrides, which are now rejected.
- routing-43-raw-catchall.cs: 1 of 18 failed. It expected cfg:40 and got cfg:unset.
- routing-12-colon-filtering.cs: 3 of 11 failed. Its apps have no configuration, so the override is now an unknown option.

generator-13 and routing-43 call AddConfiguration themselves, so I expect them to fail in the CI assembly too. I expect routing-12 to fail only when run alone, because the syntax locator's flag covers the whole CI assembly. I did not run the CI assembly.

I ran generator-13 and routing-43 with NoWarn=TWA0023 set in the environment. Without it, routing-43 does not build standalone, because two identifiers in that file, which this change does not touch, break the naming rule. The fix pass will have to rename them.

Also open are outdated docs and a missing changelog entry, no tests for the handler and behavior branches, and outdated Design comments. I added a short review note to Results in work.md.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6
