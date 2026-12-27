# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 17712d36053581624e852a208ea64ed513e1434b..b89c5205260373572a8895e2d2febe76d9c16a8a
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: changelog.md:125

Opportunity (documentation drift). The changelog did not record the breaking removal of the public parser types. Fixed in 2ac12bb0c: a BREAKING entry for task 700 under Unreleased / Removed names every public type declared in source/timewarp-nuru-parsing, says the analyzer validates route patterns only at build time, and says SafeExceptionConverter no longer writes routePattern, parseErrors or semanticErrors.

### M2 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/logging.md:206

Opportunity (documentation drift). Guides told app authors to call the parser that this change removed from the package. Fixed in 2ac12bb0c: the user guide dropped the parser logging section and sample, and its NURU_LOG_PARSER row says there is no replacement. The developer logging and debugging guides say the samples need a project reference to timewarp-nuru-parsing in this repository. source-only-packages.md says only the analyzer, of the shipped assemblies, compiles the parsing sources.

### M3 — Severity: suggestion — Status: fixed

- Location: tests/ci-tests/Directory.Build.props:54

Opportunity. The CI comments blamed timewarp-nuru for the CS0433 collision, and work.md did not say whether the task's stated result was reached. Fixed in 2ac12bb0c: both comments in Directory.Build.props and the one in tests/ci-standalone/run-standalone-tests.cs name timewarp-nuru-parsing. work.md Results says the broader goal is unmet and why the Roslyn-hosted generator tests stay standalone. The restatement now carries the task's outcome sentence. The same stale claim in the generator test files is M5.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/ci-tests/Directory.Build.props:286

Opportunity (recorded result did not cover the change). Fixed in 2ac12bb0c: work.md records `./bin/dev test --phase multi` with 2,440 passed, five skipped and zero failures, including the zsh workaround used for the passing run. It also records the package inspection commands and output. I repeated the package inspection as one targeted command (unzip and strings on the existing nupkg) to check that claim, and the output matched the record.

### M5 — Severity: nit — Status: open

- Location: tests/timewarp-nuru-tests/generator/generator-63-telemetry-without-logging-using.cs:16

Opportunity (stale comments that this change made false). Ten generator test files still say the analyzers assembly shares parsing types with timewarp-nuru (CS0433). Since 83ba7d47b the runtime has no parsing types, so the other assembly is timewarp-nuru-parsing, and the collision exists only in the multi-mode CI assembly. Trigger (produced): someone opens one of these files to learn why it runs standalone, or why it filters TimeWarp.Nuru.Analyzers out of its references. Impact: the comment sends them to the wrong project and contradicts the CI props and runner comments corrected for M3. Places, all under tests/timewarp-nuru-tests/generator/: generator-63:16, generator-65:18, generator-67:19, generator-68:20, generator-69:19, generator-72:16, generator-72b:14, generator-75:33 and :35, generator-76:22, generator-80:16. Fix, comments only: say the analyzers library defines the same parsing types as timewarp-nuru-parsing, which the multi-mode assembly references (CS0433). Where the comment explains the reference filter, keep the reason that is still true: a real app loads the assembly as an analyzer, not as a reference. Check with `git grep -nE "timewarp-nuru \(CS0433\)|timewarp-nuru's parsing" -- tests`, which should return nothing. Recurrence: state the reason once in the CI props and have the test files point there, so the next move edits one place.

## Reviewer notes

Reviewed the fix delta 17712d360..b89c52052, mainly 2ac12bb0c, against findings M1 to M4, the task and the implementer restatement. The delta touches only the changelog, four guides, comments in the CI props and standalone runner, and work.md.

M1: I listed every public type declared in source/timewarp-nuru-parsing and compared it with the new changelog entry. The entry is complete and describes the serializer change correctly.

M2: No user documentation, sample or skill still tells an app author to call the parser. The remaining mentions are in developer documents about the parsing project, where the types still exist.

M3: The comments in the CI props and the runner are correct, and the Results section states honestly that duplicate types remain between the analyzer and the parsing project. The round 1 misread is already recorded under Learnings, and the restatement now matches the task, so there is no new misread.

M4: The multi-mode result and package inspection are recorded. The targeted package check I repeated gave the same output.

A search for other uses of the old collision reason found ten generator test files that this change made wrong. That is M5, a comment-only nit. I found no correctness issue and no weakened or silenced check in the delta.
