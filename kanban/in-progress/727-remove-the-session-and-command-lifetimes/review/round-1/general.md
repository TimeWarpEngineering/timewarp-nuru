# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 57f4efd8aba7be04ec0a3ef9d494c11884541f29..8e42a84bf758daa2850a7b1a5efdfa703884f89e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: changelog.md:119

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry still describes the removed lifetimes: 'session and command instances per scope, disposed as before', an AddScoped service that injects a session- or command-scoped service, and NURU056 for a singleton that injects such a service. Trigger (produced): anyone reading the next release's notes; line 135 of the same section says these lifetimes were removed, and DependencyGraphBuilder.IsCaptiveDependency now reports only Transient dependencies. Impact: the notes contradict themselves and promise a NURU056 case that no longer exists. Fix: change the lifetime sentence to cover singletons and Scoped instances per REPL command or isolated call, and delete the last two sentences about session- and command-scoped injection. Lines 36, 128 and 129 were already updated this way. Recurrence: none worth automating; a search for 'session-' and 'command-scoped' finds it.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' looks unused after this change. Trigger (produced): the deleted nuru-service-collection-extensions.cs held the TryAdd calls, and a search of source/timewarp-nuru finds no remaining TryAdd or service-collection Replace/RemoveAll call. Impact: a dead import left by the removal; no behavior effect. Fix: delete the line and confirm with the build. Recurrence: the compiler's unused-using diagnostic does not cover this global using today; no new check proposed.

## Reviewer notes

Checked the diff against the task and the implementer's restatement; they agree, so no misread was recorded. Read the emitters, the lease, the lifetime check, the extractor lists, the docs and the five changed test files.

Correctness: source-generated Scoped services resolve from the call's own __NuruCall when a REPL command or isolated call is active, and from the process field otherwise. EndCommandServicesAsync clears tracking, fields and the active flag before the first await, disposes every tracked item in reverse and throws one AggregateException, so a failing dispose no longer leaves state behind. Under runtime DI the lease creates a scope only for REPL commands and isolated calls, clears the scope reference before disposing it, and no longer reaches into the container's private list. The REPL host call still opens no scope in either mode.

Removal: a search of the tree outside kanban finds no remaining reference to the deleted types or registration methods apart from the changelog. The IL2075 and NURU056 suppressions were removed with their code.

Tests: the deleted assertions covered only the removed lifetimes. A new REPL test forces two disposal failures and checks that all instances are disposed once and the next command starts fresh. It covers source-generated DI only; runtime DI disposal belongs to the Microsoft container. The NURU056 test now covers a Scoped service that injects a Transient, which matches the remaining rule.

Record: the results name the affected files and counts and cover the change. The five files were run before the origin/master merge; after it only a build, two devcli test files and the audit are recorded. Conclusion: no bugs, one changelog drift and one leftover import.
