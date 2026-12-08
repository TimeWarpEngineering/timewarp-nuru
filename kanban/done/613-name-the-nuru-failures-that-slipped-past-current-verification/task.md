# Name the Nuru failures that slipped past current verification

## Description

Research only. Ask Nuru which real failures got past review and tests. Nuru already has a verify skill, `skills/tw-nuru-verify/` (task 523, PR #354). It already has Doctor and Evidence steps, which are the two patterns the eval borrowed from pstack's `create-verification-skill`. Extend that skill only where a failure that actually slipped through shows a real gap. Do not build a new verify skill.

This is Busara's revised verdict letter F (REWORK, med) from the samwise / pstack eval.

Source: [evaluations/2026-12-06-poteto-samwise-weeds-into-rules.md](https://github.com/TimeWarpEngineering/timewarp-intel/blob/master/evaluations/2026-12-06-poteto-samwise-weeds-into-rules.md) in TimeWarpEngineering/timewarp-intel.

## Requirements

- Read `skills/tw-nuru-verify/SKILL.md` first.
- Ask Nuru (the repo specialist, or the project's own record) which real bugs or failures got past review and tests.
- Record those named failures in `## Results`. If none can be named, say so and change no skill.
- For each named failure, say whether `tw-nuru-verify` would have caught it. Amend `tw-nuru-verify` only for a failure it would have missed. Do not copy pstack code.
- Do not invent a full per-feature map or a periodic upkeep pass (eval options F's larger shape and G). Those wait until a real missed failure exists.

## Goal (implementer restatement)

Find, from Nuru's own record (kanban tasks, GitHub issues), the real defects that shipped past
review and the repo tests. For each one, decide whether `tw-nuru-verify` as it stands would have
caught it. Change `tw-nuru-verify` only where a named, shipped failure shows that the skill itself
would have missed it; build no new skill, no per-feature map, no upkeep pass, and copy no pstack
code.

Acceptance:

- `## Results` lists the named failures with their source (task or issue), and a caught / missed
  verdict for each against `tw-nuru-verify`.
- Every skill change traces to a named failure the skill missed, and the change is proven by a
  run of the consumer check that reproduces that failure (or shows the probe passing on the fixed
  release).
- If no failure shows a gap, `## Results` says so and the skill is unchanged.
- A short answer to the Ramani / Taratibu research question.

## Checklist

- [x] Name the real Nuru failures that slipped past current verification, or record that none were found
- [x] For each named failure, record whether `tw-nuru-verify` would have caught it
- [x] Amend `tw-nuru-verify` only for a real gap; no new skill
- [x] No skill change if no real slipped failure is named

## Results

Nuru's own record (the done kanban tasks since `tw-nuru-verify` landed in task 523, and the GitHub
issues) names more than twenty defects that shipped past review and the repo tests. Most of them
are generator bugs for one input shape: a value-type return, a constraint alias, a parenthesized
`RunAsync`, and so on. A consumer probe would not have caught those, and each now has a repo
regression test. Two named failures show a gap in the skill itself. Both are closed here. First,
the telemetry probe added `TelemetryBehavior` itself and only looked for the service name. That
hid nuru#552 (`UseTelemetry()` alone exported no command spans) and nuru#551 (OTLP `http/protobuf`
posted to `POST /` instead of `/v1/traces`). The 4.0.0-beta.6 run shows the old probe passing
while the app posted to `/`. Second, the docs step labeled a snippet `fragment` when its only
errors were in generator output. That hid nuru#585 (an anonymous-type return) and nuru#586
(`{name:string}`); task 532 recorded the second one as "the verify script classifies it as a
fragment". The probe now calls `UseTelemetry()` only, and two new cases expect `command.name` and
`POST /v1/traces`. The `otlp` mode now passes the case's `env`. A snippet whose errors are all in
`*.g.cs` is now `broken`. No new skill, no per-feature map, no upkeep pass, and no pstack code.

### Named failures and verdicts

Caught = the current skill, run on that release, reports it. Missed = it passes.

| Failure (record) | How it was found | tw-nuru-verify | Action |
|------------------|------------------|----------------|--------|
| nuru#242 stub configure APIs, nuru#296 pre-3.0 docs, state#647 poisoned cache | consumers, before 523 | caught (the reason the skill exists) | none |
| 521 `UseTelemetry()` CS1061 without a `Microsoft.Extensions.Logging` using; `tests/Directory.Build.props` hid it | users | caught: the telemetry probe is a plain `dotnet new console` with no such using | none |
| 527 `UseLogging` NURU_S999, 528 `AddCheckUpdatesRoute` CS0122, 531 `WithNuruTools` NURU_S999, 533 non-literal `OtlpEndpoint` ignored, 534 `nuru search --cli` key | the 523 consumer check on 4.0.0-beta.5 | caught | none |
| **552** `UseTelemetry()` alone emits no command spans | task 551 | **missed**: the probe added `AddBehavior(typeof(TelemetryBehavior))`, the workaround | **amended**: probe drops it; case expects `command.name` |
| **551** OTLP `http/protobuf` posts to `/`, not `/v1/{signal}` | ganda 488 (a consumer): spans never reached SigNoz | **missed**: the case only searched for the service name, and the beta.6 capture shows `POST / HTTP/1.1` while passing | **amended**: case with `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf` expects `POST /v1/traces`; `otlp` mode now applies `env` |
| **586** `{name:string}` generates CS0103 | task 532, on the beta.13 package | **missed**: the docs step called it `fragment` (532 Results) | **amended**: generated-code-only errors are `broken` |
| **585** anonymous-type return breaks `NuruUserTypesJsonContext.g.cs` (CS1001) | task 532 | **missed**: same classifier rule; its CS1001 matched no blame rule | **amended**: same rule |
| 541 delegate-handler `ILogger<T>` silently null | task 527 | missed then: add-logging had no delegate case | already closed: 541 added the `work-delegate` case (553f8b40) |
| 558, 560, 573, 609 DevCli shipped source raises RCS1194 / CA1034 / CA2000 / CA1812 / TWA0023 / TW0007 in consumers | timewarp-architecture, timewarp-multiavatar, ganda 787 | missed: the check restores TimeWarp.Nuru only | none: the CI lane `tests/devcli-consumer-check` (560, 573) compiles the content as a consumer on every PR, earlier than a post-release check |
| 529 class: generated code on internal types (IVT hid it); 583 user value-type return, 584 `ConstraintAlias` | 529's consumer lane | 528 caught; 583 and 584 missed (no probe returns an enum or uses an alias) | none: `generator-75-consumer-surface-no-ivt` compiles without IVT on every PR |
| 544 apps in one compilation share a logger factory | task 527 | missed: one app per probe; single-app consumers are unaffected | none: `generator-70-per-app-logger-factory.cs` |
| 546 `AddLogging()` with no arguments, 547 parenthesized `RunAsync`, 553 inlined lambda types under `AddBehavior` | implementers of 541, 544, 551 | missed: probes use one call shape | none: generator-68, -71/-72, -74 |
| 545 `nuru search` drops its logs | task 541 | missed: the cli step checks the success path | none: fixed in source |
| 515 unknown options silently accepted; 591-001..007 binding and error-handling gaps | ganda (a consumer); System.CommandLine migration ports | missed: probes cover happy paths | none: the repo test asserted the wrong behavior (`Should_ignore_undefined_options`); now `routing-37-unknown-options.cs` and the 591 tests |
| 509 zsh first Tab does nothing | Masoko (Nuru 3.0.0) | missed: needs interactive zsh with `compinit` | none: `completion-31-zsh-autoload.cs` |
| 616 help first column shrinks in a narrow terminal | ganda use | missed: no terminal width | none: cosmetic, fixed in the help emitter |
| 596 the check blamed Shouldly in a doc snippet | the beta.15 check | a false positive of the skill | already fixed by 596 |

The rule the skill gets amended by: a missed failure is a skill gap when the skill already claims
to cover that API or check and passed anyway (telemetry, docs classifier). A generator bug for an
input shape no probe uses belongs in a repo regression test, not a new probe.

### Ramani / Taratibu

- **Ramani:** most named failures are about input shape (types, call forms, constraint names) or
  the consumer environment (IVT, analyzer rules, global usings). They are not missed transitions.
  A statechart would not have found any of them. CsCheck generators over route patterns and
  handler signatures fit generator bugs like 583–586 better.
- Where a Ramani model does fit: Nuru's stateful runtime parts. The daemon lifecycle (508-016,
  508-017: a client from another build must not stop a server with calls in flight), the REPL,
  and completion. Exhaustive transitions with `TraceCoverage` would test those, but that belongs
  in a repo test or task, not in this consumer-verification skill.
- **Taratibu:** the check runs once per release from `tw-release`. If the release pipeline
  becomes a routine graph (task 568 looked at a Ramani state machine for it), the consumer check
  becomes one node there. Nothing to change now.

### Gates

- `./bin/dev build`: pass (0 warnings, 0 errors).
- Test files: none added or edited. The change is a bash script, a probe and markdown under
  `skills/`, which no repo build or Jaribu test compiles. `pull-request-build-01-classifier.cs`
  records `skills/tw-nuru-verify/probes/*.cs` as not needing a build. The consumer check itself is
  the test, run below.
- `./bin/dev deps check`: not run; no package reference changed.

### How to validate

The amended consumer check was run in this worktree. This machine has no `nc`, and doctor refuses
without it, so the probe runs used a validation-only `nc -l HOST PORT` shim backed by `socat` on
`PATH`. The shim is not committed.

Smoke:

```bash
# telemetry gap (551, 552): fixed release passes, pre-fix release fails
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.20 --steps probes
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.6  --steps probes
# docs classifier (585, 586): a scratch repo whose readme holds the two snippets plus a fragment
# control, tagged v4.0.0-beta.13, run with the old and the new script
nuru-consumer-check.sh --version 4.0.0-beta.13 --steps docs --repo <scratch-repo>
# no false positives on real docs: old vs new script, beta.13 and beta.20 docs
skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --version 4.0.0-beta.20 --steps docs
```

Expect (observed):

- 4.0.0-beta.20 probes: exit 0, 38 passed, 0 failed. The three telemetry cases pass: service name,
  `command.name`, `POST /v1/traces`.
- 4.0.0-beta.6 probes: all three telemetry cases FAIL. No span is exported, which is 552. The
  other 8 failures are endpoint and logging probes written against the current Mediator and
  logging API, which is expected on an old release.
- Control, 4.0.0-beta.6 with the old `AddBehavior` line put back: the service-name and
  `command.name` cases pass, and the http case FAILS. All three captures show
  `POST / HTTP/1.1`, which is 551. The old probe passed against that same bug.
- Scratch docs on 4.0.0-beta.13: the old script reports the `{message:string}` snippet (CS0103)
  and the anonymous-type snippet (CS1001) as `fragment`. The new script reports both `broken`.
  The control snippet that lacks its `Deploy` handler stays `fragment`.
- Real docs: the old and new scripts give the same `snippets.tsv` results. Beta.13 docs: 19
  broken, 41 compile, 77 fragments. Beta.20 docs: 0 broken, 47 compile, 86 fragments. The new
  rule adds no false positives.

### Review

Round 1, effort 2, roster general. Counts: bug 0, suggestion 0, nit 0 (open, fixed, and wontfix all zero). Disposition: clean. No misread between the task and `## Goal (implementer restatement)`. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Gates were not re-run; the implementer's `## Results` and `### How to validate` cover the skill change.

## Consider Taratibu and Ramani

Consider whether a Ramani statechart could drive model-based verification for Nuru (exhaustive transitions, refusals, TraceCoverage) instead of, or in addition to, a prose verify skill. The eval parked formal checks (option H) behind CsCheck property-test work; this is only a research question, not a build in this task. Taratibu applies only if a later verify step belongs in a routine graph rather than a skill body.

## Session

- Created: 2026-12-06
- 2026-12-09 implementer (claude): read Nuru's record (done kanban tasks after 523, GitHub bug issues), judged each failure against tw-nuru-verify, amended the telemetry probe and the docs classifier, proved both against old and fixed releases.
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 73fc5b59-d0b7-4482-a824-0b11100e5c4d, max-turns 500, Done — 2026-12-08T18:43:39Z
- 2026-12-09 review oracle (grok): round 1, effort 2, roster general, disposition clean. Session 01a256f8-000d-7452-9095-fc3a57fa84a1.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256f8-000d-7452-9095-fc3a57fa84a1, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-08T18:46:50Z

## Review

- Round 1: Done

## Notes

- Filed by Amina after Steven confirmed this specific task on 2026-12-06 ("ok file all of them").
- Steven also said on 2026-12-06 that Taratibu and Ramani can clarify and maybe should be considered in some of these tasks. See the section above.
- Groom 2026-12-08: rescoped from a new verify skill onto the existing `tw-nuru-verify` (task 523).
