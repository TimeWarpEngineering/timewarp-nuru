## Session

- Implementation: Codex task 713 (2026-12-27)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T13:34:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session dbc9834f-ab82-4ce1-bbc7-5ef0fb9fd746, max-turns 200, artifacts verdict.json — 2026-12-27T13:36:30Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:52:28Z

## Goal (implementer restatement)

Delete three parts of the dev CLI
- **RR-ci-tool-03:** dev build --clean does not clean what it builds.
- **RR-ci-tool-05:** dev analyze depends on a tool that nothing installs.
- **RR-ci-tool-13:** The telemetry proof is 772 lines that nothing runs.
- `dev build --clean` cleans Debug while the build makes Release, and `dev clean` already does the job.
- `dev analyze` needs a tool that nothing installs. Delete the tool manifest with it.
- Nothing runs the telemetry proof. If its rules matter, test them with an `ActivityListener` in the normal suite.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- M1: Include workflow-stage-span.cs in the CI test assembly and run the multi-mode phase.
- M2: Delete both unused System.Xml.Linq imports and reinstall the dev CLI.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
## Notes

The local build cleaned the default configuration before building Release. The workflow already runs clean separately. The analyze endpoint invoked an unrestored Roslynator tool. No active callers used the manifest or ran the proof. Incoming trace handling now lives in TelemetryBehavior and telemetry-05 already exercises it.

## Results

Removed the redundant build clean option, the analyze command and its unused tool manifest. Replaced the standalone OTLP proof with an in-process ActivityListener test for workflow stage parenting, tags, success and abort status. The shared CI assembly now compiles WorkflowStageSpan alongside its test. Existing command span tests cover incoming trace context. Removed both XML imports left by the analyze command.

Review disposition: clean after 2 rounds, general reviewer only. M1 (bug) and M2 (nit) are fixed; 0 open, 0 wontfix. See `review/review-framework.md` and `review/round-2/merged.md`.

### How to validate

- Smoke with `dotnet run --file tools/dev-cli/dev.cs -- self-install` and `./bin/dev --capabilities`. Expect clean as a separate command, only verbose on build and no analyze command. Verified. Reinstall also passed after removing both XML imports.
- `./bin/dev build` passed for all seven Release projects with zero warnings on the fix pass.
- `./bin/dev test tests/timewarp-nuru-tests/devcli/workflow-03-stage-spans.cs` passed 1 test again on the fix pass. Expect two child spans and an abort with only the three documented tags.
- `./bin/dev test tests/timewarp-nuru-tests/telemetry/telemetry-05-use-telemetry-command-spans.cs` passed 10 tests in the initial combined run. Expect valid remote parents to be honored and absent or malformed parents to start new traces.
- Smoke with `./bin/dev test --phase multi` with Zsh on PATH. Expect WorkflowStageSpanTests to compile and pass in the shared assembly. Confirmed 2,414 passed, 5 skipped, 0 failed. The first run failed three completion tests because Zsh was missing. The retry used a local Zsh 5.9.2 wrapper.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices on the fix pass. These covered active task 708, one unreadable live task store and 101 unmatched written paths.
