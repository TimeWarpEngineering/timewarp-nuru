# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b4e3bf1d8f3e5134f6c164d5ef735a41699901cc..fa8bcb1d28cd01b0504938b2da68981b06eaa66d
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: skills/tw-nuru-verify/scripts/nuru-consumer-check.sh:707

Opportunity. The widened check missed an invalid endpoint route when a block abbreviated its class bodies as `{ ... }`, because CS1519 stopped the compiler before NURU_A001 could be reported. Fixed in c81c2580c: the endpoint branch replaces `{ ... }` with `{ }` before writing Endpoint.cs, and documentation/user/features/mcp-hosting.md uses [NuruRouteGroup("cache")] with [NuruRoute("clear")]. Targeted command: `dotnet build` of the corrected block against TimeWarp.Nuru 4.0.0-beta.31, run because importing both TimeWarp.Contracts and TimeWarp.Mediator might have made IQuery or ICommand ambiguous. It reports only TWM001 errors for the omitted handlers, with no ambiguity and no NURU_A001.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-nuru-verify/SKILL.md:139

Opportunity (documentation drift). The skill described the old docs scope. Fixed in c81c2580c: it now lists all scanned paths, the program, builder and endpoint contexts, the placeholder-body replacement, and that NURU_A001 always counts as broken. The section comment in nuru-consumer-check.sh:670 is updated too. The text matches the script.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/aot-compilation.md:156

Opportunity (documentation drift). The AOT runfile examples had an unversioned #:package line, which fails to restore outside a repository with central package versions. Fixed in c81c2580c: lines 13 and 156 pin TimeWarp.Nuru@4.0.0-beta.30, and the work.md note now says the earlier check did not verify package restore. The recorded isolated `dotnet run --file app.cs -- greet Alice` restored and printed `Hello, Alice!`.

## Reviewer notes

Reviewed the delta since round 1 (b4e3bf1d8..fa8bcb1d2): the checker script, the tw-nuru-verify skill, the AOT guide, the MCP hosting page and the work.md record. The placeholder replacement runs only for endpoint blocks, and its pattern matches only a brace pair holding three dots. A search of the scanned documents found mcp-hosting.md to be the only [NuruRoute( block it affects, so the full scan not being rerun hides no newly exposed defect. The corrected MCP example keeps the `cache clear` command and builds down to missing-handler errors only. The skill text agrees with the script's paths, contexts and verdict rules. Both AOT package lines are pinned, and the recorded isolated run covers restore. The fix pass validation covers the change. The restatement matches the task, so there is no misread. M1, M2 and M3 are fixed, with no new findings.
