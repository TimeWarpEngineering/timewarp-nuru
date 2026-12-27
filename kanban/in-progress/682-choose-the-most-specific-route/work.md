## Goal (implementer restatement)

Choose the most specific route.
- **RR-gen-model-01:** Constructed: a command in a group can lose to a more general command, because the group words do not count.
- **RR-gen-model-04:** Constructed: `-s` alone never reaches an app's default command.
- **RR-surface-04:** Constructed: an option's type on one route can reject a valid command on another route.
- **Confirm first:** surface-04, with the pair `ship now --ratio {ratio:double}` and `zoom --ratio fast`. The older pair does not fail.
- Compute the score from the group words and the route words together, in one place.
- Convert option values only after the word and count checks.
- Stop reserving a lone `-s` or `--search`.

## Session

2026-12-27 · Implement task 682 in the claimed worktree.

Checked the claimed sources against the findings. Both builders scored only the segments, while IrGroupBuilder kept the prefix separate. Dispatch orders by ComputedSpecificity. The default-route guard reserved both search forms. Both the primary and alias matchers emitted conversions before checking positional counts and words.

Before changing the generator, ran `./bin/dev test tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` with the requested ship now and zoom pair. Only the new case failed (exit 1 instead of 0). The final fixture adds the one-word alias `send` to exercise a matching count with a mismatched word as well.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T07:35:30Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 06d8220c-d6bf-4b18-ad96-f96fc1588737, max-turns 80, artifacts verdict.json — 2026-12-27T07:37:24Z

## Results

RouteDefinition now scores group words alongside route segments so a grouped literal wins over a general parameter. The generator reserves only help, version and capabilities for single-flag dispatch, allowing apps to handle `-s` and `--search`. Routes and aliases check positional counts and words before converting options, so an unrelated numeric option cannot reject a valid string value.

### Review disposition

- Round 1, effort 1, roster: general (Claude Opus 5.6). Reviewed commit f819fd6bf.
- Findings: 0 bugs, 0 suggestions, 0 nits. Disposition: `clean`.
- The goal restatement matches the task. No misread.
- The review read the diff and the recorded results. It ran no build, test or audit. The recorded test run covers two files, so CI is the full-suite check.
- Files: `review/review-framework.md` and `review/round-1/`.

### How to validate

- Smoke — run `./bin/dev build`. Passed after correcting TWA0023 lambda names, with zero warnings or errors.
- Smoke — run `./bin/dev test tests/timewarp-nuru-tests/generator/generator-01b-intercept-options-and-groups.cs tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` in one call.
- `tests/timewarp-nuru-tests/generator/generator-01b-intercept-options-and-groups.cs` — 9 passed. Expect grouped status to beat the general action and both lone search forms to enable search.
- `tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs` — 5 passed, including both 1,000-case seeded walks. Random exploration stayed opt-in. Expect `zoom --ratio fast` to exit 0 and print `zoom:fast`.
- `ganda repo audit --fix` — 47 passed, 0 failed, 3 warnings reported (another live task, a task store read failure and 104 unmatched paths).

## Review

- Round 1: Done
