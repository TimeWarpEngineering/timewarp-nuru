# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b031cab59d83c0291cfa716f06f3a62f77147039..b4e3bf1d8f3e5134f6c164d5ef735a41699901cc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-nuru-verify/scripts/nuru-consumer-check.sh:697

Opportunity. The widened check still misses an invalid endpoint route in a page it scans. Trigger (produced): documentation/user/features/mcp-hosting.md:172 has [NuruRoute("cache clear", ...)], a multi-word route that NURU_A001 rejects. The block is extracted as an endpoint, but its `{ ... }` class bodies are syntax errors (CS1519). The compiler stops there and never reports NURU_A001, so artifacts/task720/docs/snippets.tsv lists mcp-hosting.md#L166 as a fragment. Impact: the defect class this task exists to catch goes unreported whenever a block abbreviates a body, and How to validate implies such routes are always reported. Targeted command, run to confirm this one bug: `dotnet build` of that block against TimeWarp.Nuru 4.0.0-beta.31, as written and with `{ }` bodies. As written it gives only CS1519; with `{ }` it gives NURU_A001. Fix: in the endpoint branch, replace a `{ ... }` placeholder body with `{ }` before writing Endpoint.cs, so the generator runs. Then correct the mcp-hosting.md example, for example with a [NuruRouteGroup("cache")] base class and [NuruRoute("clear")]. Recurrence: the check itself, once placeholder bodies no longer hide the diagnostic.

### M2 — Severity: suggestion — Status: open

- Location: skills/tw-nuru-verify/SKILL.md:139

Opportunity (documentation drift caused by this change). The skill still says the docs step extracts every C# block that contains CreateBuilder from readme.md and documentation/user/**. The script now also reads documentation/developer/guides, skills and samples, builds [NuruRoute( blocks as Endpoint.cs beside a two-line program, writes a new `endpoint` context to snippets.tsv, and always counts NURU_A001 as broken. Trigger (produced): an agent reads the skill to run the check or interpret snippets.tsv. Impact: it gets the wrong scope and meets an undocumented context value. Fix: update the docs bullet with the new paths, the endpoint wrapper and context, and the NURU_A001 rule. Also update the section comment at nuru-consumer-check.sh:670, which says only snippets that build an app are compiled. Recurrence: none automatic; the skill and script change together.

### M3 — Severity: suggestion — Status: open

- Location: documentation/developer/guides/aot-compilation.md:156

Opportunity (documentation drift). The fifth named example is presented as a complete AOT runfile but still has `#:package TimeWarp.Nuru` with no version. RR-surface-09 established that this line fails with NU1015 outside a repository with central package versions, and this task fixed the same line in skills/tw-nuru/SKILL.md. The work.md note that the example compiled as written does not cover it, because the check deletes #: directives before building. Trigger (produced): a reader copies the runfile into their own folder. Impact: restore fails. Fix: write `#:package TimeWarp.Nuru@4.0.0-beta.30` at line 156 and at line 13 of the same page, and correct the note in work.md. Recurrence: the docs step could report an unversioned #:package line before it strips directives (proposed).

## Reviewer notes

Reviewed the full diff against the task card, the implementer restatement, the RR-surface-06 and RR-surface-09 source findings from task 643, and the recorded Results with the artifacts/task720 evidence. The four endpoint examples now follow the single-literal rule in the NuruRouteAttribute Design region, and the weather example matches the sample's service and model types. The recorded run shows no NURU_A001 for the five named examples. The three tw-nuru skill edits match the card, and served-apps.md:193 supports removing the lazy-loading sentence. In the script, the endpoint branch, the multi-file directive stripping, the sibling package lookup and the shell-example ownership change read correctly, and treating NURU_A001 as always broken matches the recommended recurrence rule. The gap is that a syntax error in an abbreviated block hides that diagnostic, and one scanned page has such a block with an invalid route (M1). The verify skill was not updated for the new scope (M2), and the AOT runfile example keeps an unversioned package line (M3). The recorded gates cover the change. The restatement matches the task, so there is no misread.
