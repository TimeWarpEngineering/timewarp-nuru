# Disposition — task 684

**Date:** 2026-12-27
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1 (typed scalar shadows no longer reported) and M2 (raw catch-all shadows not reported). Commit `53ebd8b24` fixes both, with a test for each. Round 2 raised one nit about test coverage and accepted it.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M3 | nit | The code and its Design region are correct. Only a test for `tail {**args}` beside `tail` is missing, and the test pair in the diff is the one round 1 asked for. It does not justify another fix pass. | reviewer |

## Escalations

- None
