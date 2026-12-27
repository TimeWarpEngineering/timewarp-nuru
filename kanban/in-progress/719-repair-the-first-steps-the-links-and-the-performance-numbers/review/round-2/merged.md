# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 789f3ae6d7c8f47cbfe13294fd7dd25615be7932..78945a530a94ee98519d8936dbb3b54efd9a3ac0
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
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/workflow-command.cs:165

Opportunity. The link check did not run on documentation-only pull requests. Fixed: MarkdownLinks.VerifyAsync now runs in the all and classify stages before the build decision and before any GITHUB_OUTPUT write. A broken link fails classify, code falls back to true in workflow.yml, and the samples stage then runs and fails too. The Design region describes the new behavior, and Results record a failing and a passing classify run.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/features/repl-key-bindings.md:265

Opportunity (documentation drift). Old sample and test names remained as plain text. Fixed: the four REPL entries and the type converter path are links to folders that exist, and samples/overview.md is deleted with no link left to it. The test plan overview was corrected, then retired by task 717 on master.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: documentation/user/guides/architecture-choices.md:17

Opportunity (documentation drift). Old performance numbers survived on user pages. Fixed: the ~4KB figures are gone from architecture-choices.md and use-cases.md, and the '< 1ms' startup comment is gone from deployment.md.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/user/features/widgets.md:554

Opportunity. Some links resolved but did not help the reader. Fixed: the three widget demo links and the shell completion link with the dead anchor are removed. A read-only scan of 503 relative links, run to check this fix, found no missing path and no dead heading anchor.

### M5 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/markdown-links.cs:29

Violation. The check crashed on a tracked Markdown file deleted from the working tree. Fixed: a missing source file is skipped, and links that point to it are still reported. Results record this case with samples/overview.md deleted but unstaged.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/developer/guides/aot-compilation.md:214

Opportunity (documentation drift). The developer AOT guide still says '~4KB heap allocations per command' for direct delegates, while the 2026-11-21 result measures 2,344 B cold and 2,320 B warm. Trigger (produced): reading that guide beside the result file. Impact: one stale figure on a developer page. Fix: delete the line or link the result file. Recurrence: keep numbers only in the dated result files. Wontfix here: the card says to change only what it names, it does not name this page, and no scanned page links to it. A later documentation task can remove it.

## Reviewer summary

Round 2 review of task 719 at 78945a530. All five round 1 findings are fixed and nothing is open.

- M1: the link check now also runs in the pull request classify step, before any skip decision is written, so documentation-only pull requests are checked.
- M2: the old sample and test names are gone. The REPL and type converter samples are now real links, and samples/overview.md is deleted.
- M3: the ~4KB and "< 1ms" figures are gone from the user pages.
- M4: the misleading widget and shell completion links are removed.
- M5: a deleted but unstaged Markdown page no longer crashes the check.

The merge of origin/master is sound. The guide links, the root glossary link and the samples/endpoints/readme.md resolution are correct. The glossary and test plan deletions came from task 717, not from this change.

I recorded one new nit, M6, as wontfix. The developer AOT guide still says ~4KB per command, but the card does not name that page and says to change only what it names. It is a one-line follow-up if you want it.

The restatement matches the task, so I recorded no misread. The recorded Results cover the fix pass and the merge. I did not run the build, tests, audit or hooks. I ran one read-only scan of relative links and heading anchors to check the fixes for M2 and M4. It found no missing paths and no dead anchors in 503 links.

I wrote review/disposition.md (accepted-exceptions) and a review disposition section in work.md, both unstaged. The branch is behind origin/master only by kanban commits. No pull request was listed for the branch, so there is no CI result yet.
