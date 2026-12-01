# Disposition — task 607

**Date:** 2026-12-01
**Outcome:** clean
**Rounds:** 1
**Final open count:** 0

## Summary

Effort 1, general reviewer only. The three same-repo jobs (`changes`, `green-key`, `stage`) now request `["self-hosted", "linux"]` with every other `runs-on` token unchanged; `ci` and `release` stay on `ubuntu-latest`; pwsh default untouched; stale label comments updated. The audit-driven pin bumps (TimeWarp.Nuru proof pin 4.0.0-beta.19, TimeWarp.Jaribu 1.0.0-beta.20) are policy baseline and recorded in the changelog. No findings were raised.

## Exception log (if accepted-exceptions)

None.

## Escalations

- None.
