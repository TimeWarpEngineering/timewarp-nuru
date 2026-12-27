# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 57f4efd8aba7be04ec0a3ef9d494c11884541f29..8e42a84bf758daa2850a7b1a5efdfa703884f89e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:119

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry still describes the removed lifetimes: 'session and command instances per scope, disposed as before', an AddScoped service that injects a session- or command-scoped service, and NURU056 for a singleton that injects such a service. Trigger (produced): anyone reading the next release's notes; line 135 of the same section says these lifetimes were removed, and DependencyGraphBuilder.IsCaptiveDependency now reports only Transient dependencies. Impact: the notes contradict themselves and promise a NURU056 case that no longer exists. Fix: change the lifetime sentence to cover singletons and Scoped instances per REPL command or isolated call, and delete the last two sentences about session- and command-scoped injection. Lines 36, 128 and 129 were already updated this way. Recurrence: none worth automating; a search for 'session-' and 'command-scoped' finds it.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' looks unused after this change. Trigger (produced): the deleted nuru-service-collection-extensions.cs held the TryAdd calls, and a search of source/timewarp-nuru finds no remaining TryAdd or service-collection Replace/RemoveAll call. Impact: a dead import left by the removal; no behavior effect. Fix: delete the line and confirm with the build. Recurrence: the compiler's unused-using diagnostic does not cover this global using today; no new check proposed.

## Reviewer summary

Round 1 review of task 727 at 8e42a84bf. The removal is sound and matches the task: both caches, the construction provider, the disposal helper, the registrations and the generator paths are gone, and AddScoped keeps its scope per REPL command and per isolated call in both DI modes. Generated cleanup now takes the list, clears the scoped fields and flag, disposes every item in reverse and throws the collected errors together, which closes RR-emit-08. No bugs found.

Two small findings are open. M1 (suggestion): changelog.md line 119, in the same Unreleased section, still describes session and command lifetimes. M2 (nit): one global using is left with no user after the deletion.

I ran no build, tests or audit. I read the diff and the recorded results: 24 tests across the five affected files, a build after the merge, and an audit with 0 failures. Those five test files were not recorded as rerun after merging origin/master, so CI is the check for that. The branch was 0 bugs but needs a short fix pass for M1 and M2. I added a round 1 disposition note to work.md.

## Reviewer detail

fix pass needed for open findings M1, M2
