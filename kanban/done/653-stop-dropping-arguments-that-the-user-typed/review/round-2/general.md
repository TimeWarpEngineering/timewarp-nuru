# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ea07cf0acf76606993983092fa19fd1b99e3d6a9..848ee2d66795623067870fe12fb0f4fd05d1480b
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-13-ioptions-parameter-injection.cs:86

Violation, fixed. Two tests passed flat overrides (--MyKey=MyValue, --Environment=Production) that the change turned into unknown options. They now use --Test:MyKey and --Test:Environment and read the same hierarchical keys. Results says flat overrides were removed on purpose and records 5 passed for this file.

### M2 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/routing/routing-43-raw-catchall.cs:314

Violation, fixed. The raw-route test expected the flat --lines=40 to set configuration. It now uses --Tail:Lines=40 and checks both the handler and configuration. A new test pins that a flat --lines=40 reaches only the handler (cfg:unset). The names that failed TWA0023 are renamed. Results records 19 passed.

### M3 — Severity: bug — Status: fixed

- Location: tests/timewarp-nuru-tests/routing/routing-12-colon-filtering.cs:91

Violation, fixed. Three tests expected an app without configuration to drop --Section:Key=value. Those apps now call AddConfiguration(). The no-configuration case is pinned by a standalone-only check in routing-37 and by generator-52, which asserts that a plain app emits no __configArgList and runs in the CI standalone phase. Results records 11 passed.

### M4 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/configuration.md:85

Opportunity, documentation drift, fixed. The override rule is stated in configuration.md. routing.md, the System.CommandLine migration guide and the migration skill link to it and no longer describe flat or slash overrides. changelog.md has a breaking-change entry under Unreleased. One place this finding did not list is raised separately as M7.

### M5 — Severity: suggestion — Status: fixed

- Location: tests/timewarp-nuru-tests/generator/generator-52-configuration-detection.cs:309

Opportunity, fixed. generator-52 now covers a referenced endpoint handler that takes IOptions<T> through NuruEndpointAssembly and UseDirectInvoke, and a referenced behavior that takes IConfiguration. Both assert the full configuration marker and __configArgList, as does the referenced service case. Results records 17 passed.

### M6 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/locators/add-configuration-locator.cs:6

Opportunity, fixed. The three Design regions now say that the syntax search is compilation-wide, that the model adds a per-app constructor check, and that only undeclared --Section:Key=value is filtered, in configured apps only. This matches the code.

### M7 — Severity: suggestion — Status: open

- Location: documentation/user/features/agent-invocation.md:155

Opportunity, documentation drift. The page says the attached forms `--json-args=`, `--json-args:`, `/json-args=` and `/json-args:` exit 1. This task removed the slash checks from json-args-emitter.cs, and routing-33-json-args.cs:258-265 now expects /json-args={} and /json-args:{} to exit 0 and reach the handler as positional values. Trigger (produced): an agent or author reads this page, the reference for --json-args, and relies on the slash forms being rejected. Impact: the shipped docs contradict the tested behavior. Fix: list only `--json-args=` and `--json-args:` as exiting 1. If the slash form is mentioned at all, say it is an ordinary value. A search for '/json-args' outside kanban/ and artifacts/ found no other document that says this. Recurrence: none structural; routing-33 already pins the behavior.

## Reviewer notes

Reviewed the changes from 23fe1b9ba to 848ee2d66: the fix commit 908303290, the origin/master merge d17f0f45e and the kitchen commits. I also re-read the generator code from round 1 that the fixes describe.

M1 to M6 are fixed. The test changes follow the intended contract: hierarchical keys where configuration is expected, AddConfiguration() where an override must be consumed, and new checks for the flat and no-configuration cases. The compacted cases in generator-52 keep their assertions, and ShouldEmitFull now also requires __configArgList. The renames in configuration-01 and routing-24 change only identifiers. A search of the tests found no other flat or slash override that still expects the old behavior.

The source changes since round 1 are comments only, and they match the emitter, the locator and the model. The remerge diff shows that the changelog conflict was resolved by keeping both entries, with no other product change.

The samples use only the hierarchical form. A documentation search found one stale statement, about /json-args in agent-invocation.md, raised as M7.

The recorded results cover the files changed in the fix pass. After the merge, the recorded test run covers only two DevCli files plus the build and audit, which is reasonable because the merge brought in only DevCli, test-runner and kanban changes. The restatement matches the task.
