# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 789f3ae6d7c8f47cbfe13294fd7dd25615be7932..78945a530a94ee98519d8936dbb3b54efd9a3ac0
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/workflow-command.cs:165

Opportunity. The link check did not run on documentation-only pull requests. Fixed: MarkdownLinks.VerifyAsync now runs in the all and classify stages before the build decision and before any GITHUB_OUTPUT write. A broken link fails classify, code falls back to true in workflow.yml, and the samples stage then runs and fails too. The Design region describes the new behavior, and Results record a failing and a passing classify run.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/repl-key-bindings.md:265

Opportunity (documentation drift). Old sample and test names remained as plain text. Fixed: the four REPL entries and the type converter path are links to folders that exist, and samples/overview.md is deleted with no link left to it. The test plan overview was corrected, then retired by task 717 on master.

### M3 — Severity: suggestion — Status: fixed

- Location: documentation/user/guides/architecture-choices.md:17

Opportunity (documentation drift). Old performance numbers survived on user pages. Fixed: the ~4KB figures are gone from architecture-choices.md and use-cases.md, and the '< 1ms' startup comment is gone from deployment.md.

### M4 — Severity: nit — Status: fixed

- Location: documentation/user/features/widgets.md:554

Opportunity. Some links resolved but did not help the reader. Fixed: the three widget demo links and the shell completion link with the dead anchor are removed. A read-only scan of 503 relative links, run to check this fix, found no missing path and no dead heading anchor.

### M5 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/markdown-links.cs:29

Violation. The check crashed on a tracked Markdown file deleted from the working tree. Fixed: a missing source file is skipped, and links that point to it are still reported. Results record this case with samples/overview.md deleted but unstaged.

### M6 — Severity: nit — Status: wontfix

- Location: documentation/developer/guides/aot-compilation.md:214

Opportunity (documentation drift). The developer AOT guide still says '~4KB heap allocations per command' for direct delegates, while the 2026-11-21 result measures 2,344 B cold and 2,320 B warm. Trigger (produced): reading that guide beside the result file. Impact: one stale figure on a developer page. Fix: delete the line or link the result file. Recurrence: keep numbers only in the dated result files. Wontfix here: the card says to change only what it names, it does not name this page, and no scanned page links to it. A later documentation task can remove it.

## Reviewer notes

Reviewed the delta since round 1 (789f3ae6d to 78945a530): the fix commit fa937d267, the glossary alignment commit bfae8439d, and the merge of origin/master in 96b784909, including its conflict resolutions. Also compared the net task diff with origin/master to separate this task's changes from those of tasks 717 and 720.

Link check: the classify call sits before the build decision and before any output is written, so a broken link cannot end in a skip. workflow.yml defaults code to true and treats an empty green_key_run as full, so a failed classify still runs the stages. The skip for missing source files is correct and does not hide links to a deleted page.

Documentation: every place named in M2, M3 and M4 is corrected, and the new REPL and type converter links point to folders that exist. A read-only scan found no missing relative paths and no dead anchors. A search for leftover figures found one stale ~4KB line in a developer guide the card does not name, recorded as M6 (wontfix).

Merge: samples/endpoints/readme.md keeps the folder list and has the main program before the types, which is the valid order. debugging.md keeps the lowercase guide links and the root glossary link. The line-cap baseline has no net change against master.

The restatement matches the task, and the recorded validation covers both the fix pass and the merge. Conclusion: the change is ready, with no open findings.
