# Disposition — task 626

**Date:** 2026-12-12
**Outcome:** clean
**Rounds:** 3
**Final open count:** 0

## Summary

Round 1 (general reviewer, effort 2) raised no findings. All 21 pins in the task table moved to their
targets with no majors and no suppressions. `<Version>` is 4.0.0-beta.23. The task 570 proof is
recaptured on published beta.22, and the changelog Dependencies bullet matches
`Directory.Packages.props`. The recorded gates (build, targeted tests, proof run, `ganda nuget outdated`)
cover the change; CI runs the full suite.

Round 2 (general reviewer, effort 2, 431-line budget) reviewed the PR #462 `test-multi` fix pass and
raised no findings. `RunCliAsync`'s `TryArm` now captures the delay token before `Cancel()`. A
cooperating handler that finishes during `Cancel()` therefore cannot get the delay source disposed under
a later `.Token` read. `Should_cancel_the_handler_token_on_ctrl_c` is kept unchanged apart from its
comment. Its recorded reruns, together with `repl-42`, cover the change, and CI `test-multi` reruns the
multi-mode assembly.

Round 3 (general reviewer, effort 2, 525-line budget) reviewed the Amuru bump pass (`2ee481bf`) and
raised no findings. `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` are 3.0.0-beta.15 in
`Directory.Packages.props`. Every other Amuru reference is versionless and resolves through central
package management. The changelog Dependencies bullet moves Amuru from "stay current" to the 626 bumps.
The recorded build, the covering tests (`routing-33`, `routing-33b`, `check-version-08`, `routing-43`,
`repl-42`), and the empty `ganda nuget outdated` cover the change.

## Exception log (if accepted-exceptions)

None.

## Escalations

None.
