# Disposition — task 683

**Date:** 2026-12-27
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1 to M8. Commit `bc41f275c` and timewarp-ganda task 954 fix M1 to M5. Round 2 confirmed those fixes and the merge of origin/master in `9b1f2e540`, and recorded one more nit, M9.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M6 | nit | Constructed trigger: no org library declares routes without building an app. | reviewer |
| M7 | nit | Constructed trigger: no org endpoint overrides a virtual group option. | reviewer |
| M8 | nit | The card moves the rules to `ModelValidator`, where only route-level locations exist. | reviewer |
| M9 | nit | Two guide examples show consecutive optionals. They were already invalid before this task and the card limits its scope. | reviewer |

## Escalations

- None
