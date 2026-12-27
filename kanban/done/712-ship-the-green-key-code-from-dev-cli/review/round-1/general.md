# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8dc0da6ac0dad93fb47fa201d20f6075bbf8a43b..2992c73542bbcabf9b150cc1cb1c7527c16d559a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-paths.cs:40

Opportunity. GreenKeyPaths silently drops any ExcludedPrefixes entry that does not end in '/'. Both IsExcluded and ExcludedPatterns skip it, and the test Consumer_exclusions_replace_nuru_paths_and_keep_explicit_components pins that. Neither the readme row nor a Design region states the rule. Trigger: a T59 adopter writes ExcludedPrefixes: ["kanban"]. No org repo has this today; the three adoption tasks are the next to write this configuration. Impact: it fails safe, but kanban files stay in the key, so a merge that lands kanban commits never hits and CI reruns in full with no message. Fix: reject an empty prefix or one without a trailing '/' when GreenKeyPaths is constructed, with an ArgumentException that names the entry. Then delete the two EndsWith guards and change the test to expect the exception. State the trailing-slash rule in the readme row or a Design region. Recurrence: the constructor check makes the invalid configuration unrepresentable.

### M2 — Severity: nit — Status: open

- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-manifest.cs:2

Opportunity. Region text is stale after the move. The GreenKeyManifest Purpose still says it owns 'which tracked paths are inputs', but GreenKeyPaths now decides that. green-key-runner-image.cs:11 still says 'Nuru's workflow pulls none', which is a Nuru fact inside source shipped to other repositories. Trigger: a T59 adopter reads the shipped files to find where inputs are decided. Impact: the regions are the intent source and they point to the wrong type. Fix: limit the manifest Purpose to the line layout and hash, name GreenKeyPaths as the owner of input selection, and drop the Nuru sentence from the runner-image Design region. Recurrence: none beyond review; this is prose.

### M3 — Severity: nit — Status: open

- Location: kanban/in-progress/712-ship-the-green-key-code-from-dev-cli/work.md:24

Opportunity. The How to validate record does not cover the tools/dev-cli compile. The change edits tools/dev-cli/Directory.Build.props and endpoints/workflow-command.cs and adds services/nuru-green-key.cs, and the repo instructions say that project is compiled only by dev self-install. The record lists dev build, the rules test, the consumer check and the audit, but no self-install or `dotnet run --file tools/dev-cli/dev.cs`. Targeted check: `strings bin/dev`, run to see whether the installed binary was built with the change. It contains NuruGreenKey and GreenKeyPaths, so the compile happened and only the record is missing. Fix: after the M1 change, run dev self-install once and add its result to How to validate.

## Reviewer notes

Reviewed the full diff master...HEAD, all ten shipped green-key files, the Nuru configuration, the package project and props, the dev-cli and devcli-test compile lists, the consumer check, the readme row, the workflow paths-ignore list and the kitchen record. Compared the implementation with the task and the restatement, and found no mismatch.

Correctness: the ledger, event, marker, skip, log and runner-image logic is unchanged apart from fully qualified System names, which remove the need for consumer global usings. GreenKeyTree still separates global.json, the workflow file and .github/scripts before exclusions apply, so a consumer cannot exclude them from the key. A test covers this for .github/scripts. Nuru's lists match the previous hardcoded ones and the workflow paths-ignore, and the pinned manifest and key are unchanged, so existing markers stay valid.

Packaging: content/**/*.cs packs the folder, the props leave it opt-in, and the consumer check compiles it with warnings as errors.

Test changes: assertions were redirected to NuruGreenKey.GreenKeyPaths, none were loosened, and one consumer-exclusion test was added.

Other repositories: ganda's exclusions fit the new shape. Architecture's .gitkeep rule does not, which is a matter for its T59 task.

Conclusion: no bugs. One suggestion on silently ignored prefixes and two nits, on stale region text and a gap in the validation record.
