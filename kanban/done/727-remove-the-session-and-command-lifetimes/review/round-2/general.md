# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 8e42a84bf758daa2850a7b1a5efdfa703884f89e..5919b8bb73df9d90399c9d9af287d42f062c71c1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: changelog.md:119

Opportunity (documentation drift). The Unreleased 'Source-generated DI' entry described the removed session and command lifetimes and a NURU056 case that no longer exists. Fixed in afb165aea: the entry now describes singletons built once under a lock and a scope per REPL command or isolated call for AddScoped services, and the session- and command-scoped sentences are gone. It now agrees with the removal entry at line 135.

### M2 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru/global-usings.cs:7

Opportunity (deletion). 'global using Microsoft.Extensions.DependencyInjection.Extensions;' had no user left after the removal. Fixed in afb165aea: the line is deleted, a search of source/timewarp-nuru finds no remaining caller that needs it, and the recorded build passed.

## Reviewer notes

Reviewed the fix delta 8e42a84bf..5919b8bb7. Outside the kanban folder it changes one changelog entry and removes one global using.

M1: the rewritten entry matches the code. IsCaptiveDependency in dependency-graph-builder.cs reports only Transient dependencies, so dropping the old NURU056 sentence is correct. A search of the .cs and .md files outside kanban finds the removed lifetimes named only in the breaking-change entry at changelog.md:135, which is intended.

M2: the remaining TryAdd names in source are generator code that recognises user registrations, plus unrelated dictionary calls. The generator's lowering code carries its own using text, so it does not depend on the deleted line.

The implementer's restatement still matches the task, so no misread was recorded. The recorded build and audit cover this delta. Conclusion: both findings are fixed and there are no new ones.
