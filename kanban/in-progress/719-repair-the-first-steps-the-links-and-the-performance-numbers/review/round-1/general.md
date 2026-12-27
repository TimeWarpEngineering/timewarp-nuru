# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d957192cfcc1ba30aa6123abfcdc2e388dd9567d..789f3ae6d7c8f47cbfe13294fd7dd25615be7932
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: tools/dev-cli/endpoints/verify-samples-command.cs:51

Opportunity. The link check does not run on the pull requests most likely to break a link. Trigger (produced): a pull request that changes only documentation/**, skills/**, .agent/** or samples/**/*.md. PullRequestBuildClassifier returns code=false for it, so workflow.yml skips the samples stage. A push to master that changes only documentation/** gets no run at all (paths-ignore). Impact: a broken link merges green, then the next unrelated code pull request fails its samples stage. Fix: keep the call in verify-samples as the card asks, and also call MarkdownLinks.VerifyAsync in the classify path of tools/dev-cli/endpoints/workflow-command.cs, before WriteGitHubOutputAsync("code", ...). The changes job runs classify on every pull request. A throw there leaves code and green_key_run empty, which workflow.yml treats as a full build, so the samples stage then runs and fails the required ci check. Update the Design region in workflow-command.cs, which says classify runs only the build decision. Recurrence: the classify call is itself the enforcement.

### M2 — Severity: suggestion — Status: open

- Location: documentation/user/features/repl-key-bindings.md:265

Opportunity (documentation drift, RR-surface-07 'file names from an older folder layout'). Old names remain as plain text, which the link check cannot see. (1) repl-key-bindings.md:265-268 lists 01-repl-cli-dual-mode.cs, 02-repl-custom-keys.cs, 03-repl-options.cs and 04-repl-complete.cs directly under the link this change repaired; samples/endpoints/10-repl holds basic, custom-keys, dual-mode and options. (2) documentation/user/reference/supported-types.md:351 names samples/10-type-converters/; the folder is samples/endpoints/08-type-converters/. (3) samples/overview.md lists basic, console-logging, async, serilog, delegates and mediator, none of which exist as folders under samples/; samples/readme.md already covers this content. (4) tests/timewarp-nuru-tests/test-plan-overview.md:17, :42, :75, :141 and :231 name Tests/TimeWarp.Nuru.Tests/... and Tests/Scripts/run-jaribu-tests.cs, beside the links this change repaired. Trigger (produced): a reader follows the listed name. Impact: the file is not there. Fix: list the four real REPL folders, make the type converters path a link, delete samples/overview.md, and correct the test plan locations and runner path (tests/ci-tests/run-ci-tests.cs). Recurrence: write sample paths as links so MarkdownLinks checks them.

### M3 — Severity: suggestion — Status: open

- Location: documentation/user/guides/architecture-choices.md:17

Opportunity (documentation drift, RR-surface-08). The deleted tables' numbers survive on user pages. architecture-choices.md:17 and :110 still say '~4KB memory footprint', on the same page whose performance block was replaced; documentation/user/use-cases.md:42 and :385 repeat it. The linked 2026-11-21 result measures 2,344 B cold and 2,320 B warm. documentation/user/guides/deployment.md:20 says 'Instant startup: < 1ms', while the 2026-01-21 AOT result that performance.md now links measures bench-nuru at 3.2 ms mean and 2.7 ms minimum. performance.md also links to deployment.md, so a reader meets both claims. Trigger (produced): reading these pages together. Impact: the published numbers still contradict the repository's own measurements, which is the defect the card names. Fix: remove the ~4KB figures and the '< 1ms' comment, or link the result file in their place. Recurrence: keep numbers only in the dated result files.

### M4 — Severity: nit — Status: open

- Location: documentation/user/features/widgets.md:554

Opportunity. Some repaired links pass the check but do not help the reader. widgets.md:554-556 'Rule Widget Demo', 'Panel Widget Demo' and 'Table Widget Demo' now point to headings on the same page under See Also, so they promise a demo and scroll back to the text just read. Fix: delete the three lines, because no rule, panel or table demo sample exists. Also, documentation/user/features/shell-completion.md:647 links to ../getting-started.md#shell-completion-tab-completion, and getting-started.md has no completion heading. Fix: remove that line. The dead anchor is older than this change and was found with one read-only script that compared link anchors with headings, run to check the recorded claim of zero missing links. Trigger (produced): clicking the link. Impact: the reader lands in the wrong place.

### M5 — Severity: nit — Status: open

- Location: tools/dev-cli/services/markdown-links.cs:29

Violation. git ls-files lists a tracked file even after it is deleted from the working tree, and File.ReadAllTextAsync then throws FileNotFoundException. Trigger (produced): delete a Markdown page, as this task did with the tutorials page, and run dev verify-samples before staging. Impact: the command stops with an unrelated exception and no broken-link list, at the moment a link check is most useful. CI is not affected, because its checkout is clean. Read from the code, not run. Fix: skip a listed file when File.Exists(source) is false; links that point to it are still reported as broken.

## Reviewer notes

Reviewed the full diff against the merge base with origin/master, the task card, the implementer restatement, the recorded Results, the new MarkdownLinks service, its call site in verify-samples, and the CI path that decides when the samples stage runs.

Correctness of the named repairs: the install commands, the 4.0 note, the readme example order, the folder lists, the new sample run commands and the benchmark date, machine and .NET version all match the files in the repository. A read-only scan confirmed that no relative link path is missing outside kanban and .agent/workspace. The restatement matches the task.

Link check: the regex, URL skip, fragment handling and path resolution are sound for the inline links in use. No reference-style or angle-bracket links exist in the scanned files. The git call keeps the default exit-code validation, unlike the sites that opt out with WithNoValidation. Two gaps remain: it does not run on documentation-only pull requests (M1), and it crashes on an unstaged deletion (M5).

Completeness: stale names in plain text (M2) and stale performance figures (M3) remain in the same class the card describes, several of them on pages this change edited. A few links resolve but do not help the reader (M4).

The recorded validation covers the change: both quick starts were run on 4.0.0-beta.31, the link check was shown to fail on a bad link and pass after its removal, and the build and audit passed. Conclusion: the change is sound, with no bug-severity finding, but five smaller findings need a fix pass.
