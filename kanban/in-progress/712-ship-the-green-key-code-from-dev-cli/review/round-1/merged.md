# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8dc0da6ac0dad93fb47fa201d20f6075bbf8a43b..2992c73542bbcabf9b150cc1cb1c7527c16d559a
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-paths.cs:40

Opportunity. GreenKeyPaths silently drops any ExcludedPrefixes entry that does not end in '/'. Both IsExcluded and ExcludedPatterns skip it, and the test Consumer_exclusions_replace_nuru_paths_and_keep_explicit_components pins that. Neither the readme row nor a Design region states the rule. Trigger: a T59 adopter writes ExcludedPrefixes: ["kanban"]. No org repo has this today; the three adoption tasks are the next to write this configuration. Impact: it fails safe, but kanban files stay in the key, so a merge that lands kanban commits never hits and CI reruns in full with no message. Fix: reject an empty prefix or one without a trailing '/' when GreenKeyPaths is constructed, with an ArgumentException that names the entry. Then delete the two EndsWith guards and change the test to expect the exception. State the trailing-slash rule in the readme row or a Design region. Recurrence: the constructor check makes the invalid configuration unrepresentable.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-devcli/content/any/green-key/green-key-manifest.cs:2

Opportunity. Region text is stale after the move. The GreenKeyManifest Purpose still says it owns 'which tracked paths are inputs', but GreenKeyPaths now decides that. green-key-runner-image.cs:11 still says 'Nuru's workflow pulls none', which is a Nuru fact inside source shipped to other repositories. Trigger: a T59 adopter reads the shipped files to find where inputs are decided. Impact: the regions are the intent source and they point to the wrong type. Fix: limit the manifest Purpose to the line layout and hash, name GreenKeyPaths as the owner of input selection, and drop the Nuru sentence from the runner-image Design region. Recurrence: none beyond review; this is prose.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/712-ship-the-green-key-code-from-dev-cli/work.md:24

Opportunity. The How to validate record does not cover the tools/dev-cli compile. The change edits tools/dev-cli/Directory.Build.props and endpoints/workflow-command.cs and adds services/nuru-green-key.cs, and the repo instructions say that project is compiled only by dev self-install. The record lists dev build, the rules test, the consumer check and the audit, but no self-install or `dotnet run --file tools/dev-cli/dev.cs`. Targeted check: `strings bin/dev`, run to see whether the installed binary was built with the change. It contains NuruGreenKey and GreenKeyPaths, so the compile happened and only the record is missing. Fix: after the M1 change, run dev self-install once and add its result to How to validate.

## Reviewer summary

Task 712 round 1 review, effort 2, general axis, reviewed at 2992c7354. The change moves the nine green-key files from tools/dev-cli/services to source/timewarp-nuru-devcli/content/any/green-key, adds GreenKeyPaths as the exclusion configuration, and keeps Nuru's own lists in tools/dev-cli/services/nuru-green-key.cs.

The move preserves behavior. Apart from fully qualified System names and the new GreenKeyPaths parameter, the logic is unchanged. Nuru's exclusion list equals the workflow paths-ignore list, and the pinned v1 key test keeps its expected digest. The package glob ships the folder, the package props do not auto-compile it, and the consumer check compiles it. No reference to the old paths remains outside kanban. The implementer restatement matches the task, so I recorded no misread. Master is 24 commits ahead but touches none of the DevCli, dev-cli or green-key test files.

Three findings are open, none a bug. M1: a prefix without a trailing slash is silently ignored and the rule is documented nowhere. M2: two shared region comments are stale after the move. M3: the recorded validation does not say that tools/dev-cli was compiled.

I ran no build, test, audit or hooks. For M3 I ran one targeted read-only check, `strings bin/dev`, to see whether the installed binary contains the new types. It does.

Follow-up for T59, not a finding here: timewarp-architecture keeps kanban column .gitkeep files as key inputs because its template packs them, and it uses per-gate markers. Prefix and exact-file exclusions cannot express the .gitkeep rule, so its adoption task must handle that. Ganda's four prefixes fit the new configuration as is.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
