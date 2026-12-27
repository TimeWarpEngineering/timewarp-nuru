# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b4e3bf1d8f3e5134f6c164d5ef735a41699901cc..fa8bcb1d28cd01b0504938b2da68981b06eaa66d
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-nuru-verify/scripts/nuru-consumer-check.sh:707

Opportunity. The widened check missed an invalid endpoint route when a block abbreviated its class bodies as `{ ... }`, because CS1519 stopped the compiler before NURU_A001 could be reported. Fixed in c81c2580c: the endpoint branch replaces `{ ... }` with `{ }` before writing Endpoint.cs, and documentation/user/features/mcp-hosting.md uses [NuruRouteGroup("cache")] with [NuruRoute("clear")]. Targeted command: `dotnet build` of the corrected block against TimeWarp.Nuru 4.0.0-beta.31, run because importing both TimeWarp.Contracts and TimeWarp.Mediator might have made IQuery or ICommand ambiguous. It reports only TWM001 errors for the omitted handlers, with no ambiguity and no NURU_A001.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-nuru-verify/SKILL.md:139

Opportunity (documentation drift). The skill described the old docs scope. Fixed in c81c2580c: it now lists all scanned paths, the program, builder and endpoint contexts, the placeholder-body replacement, and that NURU_A001 always counts as broken. The section comment in nuru-consumer-check.sh:670 is updated too. The text matches the script.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/developer/guides/aot-compilation.md:156

Opportunity (documentation drift). The AOT runfile examples had an unversioned #:package line, which fails to restore outside a repository with central package versions. Fixed in c81c2580c: lines 13 and 156 pin TimeWarp.Nuru@4.0.0-beta.30, and the work.md note now says the earlier check did not verify package restore. The recorded isolated `dotnet run --file app.cs -- greet Alice` restored and printed `Hello, Alice!`.

## Reviewer summary

Round 2 review of task 720 at fa8bcb1d2: M1, M2 and M3 are fixed and there are no new findings. Disposition: clean.

M1: the docs check now turns `{ ... }` placeholder bodies into `{ }` before it writes Endpoint.cs, so route analysis runs. The mcp-hosting.md example keeps the `cache clear` command through a "cache" route group and a single-word "clear" route. M2: the tw-nuru-verify skill now lists the scan paths, the three snippet contexts and the NURU_A001 rule, and these match the script. M3: both AOT runfile examples pin TimeWarp.Nuru@4.0.0-beta.30, and the work.md note no longer claims that the earlier run verified restore.

I did not run the build, test suite, audit or hooks; I relied on the recorded Results. The full docs scan was not rerun after the fix pass. I searched the scanned documents, and mcp-hosting.md has the only [NuruRoute( block with a `{ ... }` body, so the new rule changes no other snippet.

I ran one targeted command, `dotnet build` of the corrected mcp-hosting.md block against TimeWarp.Nuru 4.0.0-beta.31. The reason was a suspected ambiguous-name error, because the example now imports both TimeWarp.Contracts and TimeWarp.Mediator. There was none: the only errors were TWM001 (missing handlers, which the example omits), and NURU_A001 is gone.

I added the round 2 result and disposition to `## Results` in work.md. The implementer's restatement matches the task, so there is no misread to record.

Left behind: scratch folders /tmp/nuru720r2-ENDb (this round) and /home/steve/.cache/nuru-review-4Rlg (round 1). The files I put in this round's folder are only for that check, and round 1 recorded the same for its folder.

Follow-ups outside this card: samples/aspire-otel/overview.md:32 is still a doc defect, so --docs-strict cannot pass yet. Unversioned `#:package TimeWarp.Nuru` lines remain in both logging pages, deployment.md, migrating-to-3.0.md and one blip post.
