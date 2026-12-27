## Goal (implementer restatement)

Repair the first steps, the links and the performance numbers
- **RR-surface-05:** Documentation drift: the first steps do not work with the package they install.
- **RR-surface-07:** Documentation drift: links and file names from an older folder layout.
- **RR-surface-08:** Documentation drift: the published performance numbers contradict the repository's own measurements.
- Install with `--prerelease` until 4.0.0 is stable. Repair the links, and add a link check to the samples stage and PR classification, including documentation-only changes. Deleted pages are skipped as sources while links to them still fail. Replace the
  performance tables with a link to the newest result file.
- The count of 27 other documents with old links was not repeated. Count again before deleting a page.
- **Where:** `readme.md:22`; `:30-62`; `documentation/user/getting-started.md:10`; `:40-76`
- **Fix:** write `dotnet add package TimeWarp.Nuru --prerelease` until 4.0.0 is stable, and say that the page describes 4.0.
- **Where:** `readme.md:203-213`; `:292`; `:296`; `:313`; `samples/readme.md`; `samples/endpoints/readme.md`;
`documentation/user/tutorials/overview.md:9-54`; `.agent/local/nuru-specific.md:8`; `:18`; `:33`; 27 more documents
- **Fix:** repair the links. Delete the tutorials page. Replace the file tables in the sample readmes with a list of folders.
- **Where:** `documentation/user/reference/performance.md:7-90`; `readme.md:215-223`; `documentation/user/reference/overview.md:46-47`;
`documentation/user/guides/architecture-choices.md:134-139`
- **Fix:** delete the page's tables, and the table in the readme. Link to the newest result file, with its date and machine.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

2026-12-27 — Checked the claimed worktree and compared the review findings with the current layout.

Before deleting the tutorials index, the scan found 68 broken links among 475 relative paths across 27 affected Markdown files. It excluded kanban and .agent/workspace, as in the review. All six tutorial targets were missing. Removed the one incoming index link and the obsolete Cocona sample references. The new samples check tests inline local paths, including images, and skips external URLs and heading fragments.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T14:44:06Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 206bc711-fe2c-4b20-9ab7-d4ae96ffd162, max-turns 200, artifacts verdict.json — 2026-12-27T14:46:35Z

Before removing samples/overview.md, a fresh scan of 483 relative paths found zero broken links and zero links to that page. Round 1 fixes address M1 and M5 in classification and source discovery, M2 in sample and test paths, M3 in the performance guidance and M4 in the widget and shell completion links.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T14:54:23Z

Aligned the lexer and developer guides with the root glossary from task 717. Preserved its retirement of the duplicate glossary and four test plans, and removed their three stale line-cap entries. A three-way preview still overlaps in documentation/developer/guides/debugging.md. Keep the task branch’s logging.md and route-pattern-syntax.md links alongside ../../../glossary.md.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, audit deferred to verify — 2026-12-27T15:01:05Z

Merged origin/master at bf510eeb4 into task 719. Kept the newer task log, both lowercase guide links and the root glossary link.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T15:08:54Z
- Conflict: verify found origin/master (bf510eeb4) conflicting in documentation/developer/guides/debugging.md; implement merges that commit and resolves (try 1 of 2) — 2026-12-27T15:01:19Z

## Results

The README and getting-started guide install Nuru 4.0 prereleases and give runnable examples for both DSLs. The sample indexes now point to folders. Repaired the broken documentation links and added an offline relative link check to the samples stage and PR classification, including documentation-only changes. Deleted pages are skipped as sources while links to them still fail. The performance references now point to the November 21, 2026 benchmark with its machine details and distinguish warm and cold calls from native executable startup.

### How to validate

- Smoke — In a new console app, run `dotnet add package TimeWarp.Nuru --prerelease`, copy each quick start separately and run `dotnet run -- add 15 25`. Expect `15 + 25 = 40`. Both README and both guide variants passed with 4.0.0-beta.31.
- `./bin/dev build` passed. The fix pass also passed after CLI self-install. No standalone test references VerifySamplesCommand, WorkflowCommand or MarkdownLinks. The changed test plans are Markdown.
- `./bin/dev verify-samples --category hybrid` rejected a temporary link to `missing-719.md#example` in readme.md as expected. After removing it, the check passed and all four hybrid samples built. An independent scan found zero missing paths among 483 relative links.
- Smoke — With samples/overview.md deleted but unstaged, temporarily link to it from readme.md and run `./bin/dev workflow --mode pr --stage classify` with GITHUB_OUTPUT set to an empty file. Expect a failure naming the link and no outputs. Remove the link and expect successful classification. Both passed locally.
- `ganda repo audit --fix` passed on both passes with 47 checks, zero failures and three warnings. The report lists other active task kitchens, an unavailable task store read and 33 unmatched written paths.

- The verification fix passed `./bin/dev build`. No executable test changed or was named. An offline scan resolved all 466 local Markdown paths.
- At 2026-12-27T15:00:47Z, `ganda repo audit --fix` had 46 passes, three warnings and one refusal after removing the stale entries. The shrink-only line-cap baseline still includes five workspace reports and ubiquitous-language.md that origin/master retired. Verify needs the newer base.

- Merge validation at bf510eeb4 — `./bin/dev build` passed. No standalone test covers the guide or was named in the finding.
- Smoke — Run `./bin/dev verify-samples --category hybrid`. Expect valid relative Markdown links and four successful sample builds. Both passed.
- `ganda repo audit --fix` passed after the merge resolved the baseline refusal. All 47 checks passed with three warnings about other task kitchens, a task store read and 32 unmatched paths.

### Review disposition

- Two rounds, effort 3, one general reviewer. Outcome: accepted-exceptions, with no open findings.
- Fixed: three suggestions (M1, M2, M3) and two nits (M4, M5).
- Wontfix: one nit (M6). documentation/developer/guides/aot-compilation.md:214 still says `~4KB` per command. The card does not name this developer guide, and no scanned page links to it.
- Records: review/review-framework.md, review/round-2/merged.md and review/disposition.md.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5
- Round 2: Done
