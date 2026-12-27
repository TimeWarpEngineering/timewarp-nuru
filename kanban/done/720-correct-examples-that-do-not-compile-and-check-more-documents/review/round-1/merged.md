# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b031cab59d83c0291cfa716f06f3a62f77147039..b4e3bf1d8f3e5134f6c164d5ef735a41699901cc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-nuru-verify/scripts/nuru-consumer-check.sh:697

Opportunity. The widened check still misses an invalid endpoint route in a page it scans. Trigger (produced): documentation/user/features/mcp-hosting.md:172 has [NuruRoute("cache clear", ...)], a multi-word route that NURU_A001 rejects. The block is extracted as an endpoint, but its `{ ... }` class bodies are syntax errors (CS1519). The compiler stops there and never reports NURU_A001, so artifacts/task720/docs/snippets.tsv lists mcp-hosting.md#L166 as a fragment. Impact: the defect class this task exists to catch goes unreported whenever a block abbreviates a body, and How to validate implies such routes are always reported. Targeted command, run to confirm this one bug: `dotnet build` of that block against TimeWarp.Nuru 4.0.0-beta.31, as written and with `{ }` bodies. As written it gives only CS1519; with `{ }` it gives NURU_A001. Fix: in the endpoint branch, replace a `{ ... }` placeholder body with `{ }` before writing Endpoint.cs, so the generator runs. Then correct the mcp-hosting.md example, for example with a [NuruRouteGroup("cache")] base class and [NuruRoute("clear")]. Recurrence: the check itself, once placeholder bodies no longer hide the diagnostic.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-nuru-verify/SKILL.md:139

Opportunity (documentation drift caused by this change). The skill still says the docs step extracts every C# block that contains CreateBuilder from readme.md and documentation/user/**. The script now also reads documentation/developer/guides, skills and samples, builds [NuruRoute( blocks as Endpoint.cs beside a two-line program, writes a new `endpoint` context to snippets.tsv, and always counts NURU_A001 as broken. Trigger (produced): an agent reads the skill to run the check or interpret snippets.tsv. Impact: it gets the wrong scope and meets an undocumented context value. Fix: update the docs bullet with the new paths, the endpoint wrapper and context, and the NURU_A001 rule. Also update the section comment at nuru-consumer-check.sh:670, which says only snippets that build an app are compiled. Recurrence: none automatic; the skill and script change together.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/developer/guides/aot-compilation.md:156

Opportunity (documentation drift). The fifth named example is presented as a complete AOT runfile but still has `#:package TimeWarp.Nuru` with no version. RR-surface-09 established that this line fails with NU1015 outside a repository with central package versions, and this task fixed the same line in skills/tw-nuru/SKILL.md. The work.md note that the example compiled as written does not cover it, because the check deletes #: directives before building. Trigger (produced): a reader copies the runfile into their own folder. Impact: restore fails. Fix: write `#:package TimeWarp.Nuru@4.0.0-beta.30` at line 156 and at line 13 of the same page, and correct the note in work.md. Recurrence: the docs step could report an unversioned #:package line before it strips directives (proposed).

## Reviewer summary

Round 1 review of task 720 at b4e3bf1d8 found three open suggestions and no bugs, so it needs a fix pass.

What is right: the four endpoint examples now use a single-word route plus [Parameter] properties. The AOT local functions were already replaced by task 681. The three tw-nuru skill statements match the card. The snippet check now reads skills/, samples and documentation/developer/guides, and builds endpoint blocks next to a two-line program. The implementer's restatement matches the task, so there is no misread to record.

What is open:
- M1: the check still misses an invalid route in a page it scans. documentation/user/features/mcp-hosting.md:172 has [NuruRoute("cache clear")], which the analyzer rejects. The block's `{ ... }` bodies are syntax errors that stop the compiler before the generator can report NURU_A001, so the recorded run calls it a fragment.
- M2: the tw-nuru-verify skill still describes the old docs scope.
- M3: the AOT runfile example still has no package version, the same fault this task fixed in the tw-nuru skill.

Commands run: I did not run the build, test suite or audit; I relied on the recorded Results and the artifacts/task720 evidence. I ran one targeted check for M1, building the mcp-hosting.md block against TimeWarp.Nuru 4.0.0-beta.31 as written and again with `{ }` bodies. As written it reports only CS1519; with `{ }` it reports NURU_A001.

Left behind: a hook refused to delete my scratch folder /home/steve/.cache/nuru-review-4Rlg because it is outside the worktree. It holds only that check's files and is safe to delete.

Follow-ups outside this card: samples/aspire-otel/overview.md:32 is now reported as a doc defect, so --docs-strict cannot pass until it is fixed; the implementer disclosed this. Unversioned `#:package TimeWarp.Nuru` lines also remain in both logging pages, deployment.md, migrating-to-3.0.md and a blip post.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
