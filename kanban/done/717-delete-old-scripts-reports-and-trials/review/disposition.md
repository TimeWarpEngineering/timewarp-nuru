# Disposition — task 717

**Date:** 2026-12-27
**Outcome:** accepted-exceptions
**Rounds:** 3
**Final open count:** 0

## Summary

The fix pass corrected both round 1 findings in `glossary.md`. M1 and M2 are fixed. Round 2 raised one nit on the new wording and accepted it as is. Round 3 reviewed the merge of `origin/master` that resolved the CI conflict and raised no new findings.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M3 | nit | The `CompiledRoute` entry says `Segments` has a matcher for each segment. A `--` separator produces none. The glossary does not call the separator a segment, and the Design region in `compiler.cs` states the rule. | reviewer |
