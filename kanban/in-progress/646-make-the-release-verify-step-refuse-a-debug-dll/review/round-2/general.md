# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: de21df3bc0c7061af641e1f2fa57f757cf65a614..e5a21ed7beed3ec4d6ecd2f76d4f747430194576
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/developer/guides/releasing.md:239

Opportunity, documentation drift. Step 5/6 of the release guide did not mention the new DLL check or how to recover from its refusal. Fixed in 69962eb94: the guide now says every DLL in every package is opened, quotes the abort text exactly as workflow-command.release.cs prints it, explains that rerunning CI on the tagged commit reproduces the failure, and gives the remedy (upgrade the named dependency or fix the project's Release configuration, then bump the version and release from the corrected commit).

### M2 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:5

Opportunity, documentation drift. The DevCli migration notes and the changelog did not mention FindDebugAssemblies or the nullable ReadAssemblyBuildInfo result. Fixed in 69962eb94: a section headed "Next release after 4.0.0-beta.31" says Release packages must come first, that updating DevCli alone leaves the check inactive in a custom pipeline, where to call it and when to stop, and that a native DLL returns null. The Unreleased section of changelog.md has an entry for 646 that links to the notes.

## Reviewer notes

Reviewed the changes from de21df3bc to e5a21ed7b: changelog.md, the release guide, the DevCli migration notes and the kanban files. No product code or tests changed since round 1.

Accuracy: the guide's order (file names first, then DLLs), its abort text and its description of the output match the verify step in workflow-command.release.cs. The refusal rule it states, marked Debug or optimizations disabled, matches NupkgLayoutCheck.FindDebugAssemblies. The migration notes name the right methods and arguments, and the null result for a native DLL matches ReadAssemblyBuildInfo.

Recovery advice: correct. The release promotes the artifact built from the tagged commit, so only a fix in a new commit with a new version gets past the refusal.

Restatement: it still matches the task, so there is no misread to record.

Record: the Results section covers the fix pass, and the earlier build and test results still apply because no code changed.

Conclusion: M1 and M2 are fixed, with no new findings.
