## Goal (implementer restatement)

Correct examples that do not compile, and check more documents
- **RR-surface-06:** Documentation drift: five examples cannot compile, and the check that should find them does not look there.
- **RR-surface-09:** Documentation drift: three wrong statements in the tw-nuru skill.
- Correct the five examples. The fifth is the local function of task 681. Correct the three statements in the `tw-nuru` skill.
- Add `skills/`, the sample readmes and the developer guides to the snippet check.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- Build a block with `[NuruRoute(` next to a two-line main program.
- Delete the first sentence. Write `#:package TimeWarp.Nuru@4.0.0-beta.30`, and name the HTTP package.

## Session

- 2026-12-27 · Task 720 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T14:42:47Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 919fe3f2-e3a9-42ec-86ad-d61cd05f3de5, max-turns 80, artifacts verdict.json — 2026-12-27T14:45:21Z

## Review

- Round 1: Blocked — open M1, M2, M3

## Notes

- Checked the cited locations against the review. Task 681 (a9a81beb3) already replaced the AOT local functions with static methods. The example at line 155 compiled as written.
- The checker compiles endpoint declarations in Endpoint.cs alongside a two-line Program.cs. Only programs can own a page's shell examples. The first strict scan tried to run the getting-started page's greet command against its isolated add class. The final scan avoids that false association.
- The expanded scan exposed a separate example at samples/aspire-otel/overview.md:32. It calls a reader-defined AddMyCustomDefaults extension without supplying it (CS1061). This remains visible as a doc defect outside the five named examples. No diagnostic was suppressed.

## Results

Corrected four endpoint examples to bind arguments through parameter properties and verified the AOT fix from task 681. The consumer check now scans skills, sample Markdown and developer guides, compiles isolated endpoints and reports NURU_A001 even when application types are missing. The tw-nuru skill now pins the runfile package, identifies Microsoft.Extensions.Http and points readers to the served-apps guidance for singleton lifetime.

### How to validate

- Smoke — Run `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh --steps docs --version 4.0.0-beta.31 --docs-ref HEAD` and inspect docs/snippets.tsv. Run the endpoint quick example with `greet Alice`.
- Expect — All five examples appear without NURU_A001. The quick example prints `Hello, Alice!`. Deployment and weather need their application services. An invalid multi-word route must still report NURU_A001 alongside CS0246.
- `./bin/dev build` passed with zero warnings and errors. No C# production or test files changed. No standalone test file covers the shell checker.
- `bash -n skills/tw-nuru-verify/scripts/nuru-consumer-check.sh` passed. A mixed CS0246/NURU_A001 input to nuru_errors retained NURU_A001.
- Consumer smoke above against the edited snapshot passed in report mode. Of 197 snippets, 36 used the endpoint wrapper. 59 compiled, 137 were fragments and one was broken (Aspire, above). The initial `--docs-strict` scan failed and the remaining Aspire defect still prevents a clean strict verdict.
- Ran the compiled quick example with `greet Alice` and got `Hello, Alice!`. Telemetry and AOT compiled. A focused `--steps docs --docs readme --docs-strict` run with temporary service registrations and stand-ins compiled both service-dependent snippets. Running `deploy staging` printed `Deployed to staging` and `weather Bangkok` printed `Bangkok: 23.0°C`.
- `ganda repo audit --fix` passed with 47 checks, zero failures and three warnings after removing an extra blank line to meet the skill line cap.

### Review

- Round 1 (effort 1, roster: general) at b4e3bf1d8: 3 open suggestions, 0 bugs, 0 nits. Disposition is pending a fix pass.
- M1: the check misses the invalid `[NuruRoute("cache clear")]` in `documentation/user/features/mcp-hosting.md:172`. M2: `skills/tw-nuru-verify/SKILL.md:139` describes the old docs scope. M3: the AOT runfile example has no package version.
- Findings are under `review/round-1/`.
