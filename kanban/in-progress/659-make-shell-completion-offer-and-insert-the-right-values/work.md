## Goal (implementer restatement)

Make shell completion offer and insert the right values
- **RR-emit-01:** Completion offers commands the app cannot route.
- **RR-x-02:** Shell completion completes the last word on the line, not the word at the cursor.
- **RR-repl-12:** Constructed: shell completion inserts values with spaces or colons wrongly.
- Remove the unfiltered endpoint list from both completion emitters.
- Cut the word list at the cursor once, at the start of the emitted method. Then send the real cursor position from PowerShell. x-02 was found by reading only, so start with a failing test.
- Quote values with spaces in bash and PowerShell, and handle colons in bash.
- **Done when** tests cover a filtered app, a cursor on a middle word, and values with a space and a colon.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Implementer walk for task 659 on 2026-12-27.

Confirmed that the scaffold already computes the app's routable endpoints. Both completion emitters appended every endpoint again. The new middle-word test failed before the provider change with 13 other tests passing. The endpoint test also needed a registry parameter rename for TWA0023. Moved test comments into Design for TWA0053.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T02:34:55Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3665fea6-9c46-4e9b-b848-c5efcca0299f, max-turns 120, artifacts verdict.json — 2026-12-27T02:38:17Z

## Results

Shell and REPL completion now offer only commands the app can route. The generated shell provider ignores arguments after the cursor, and PowerShell uses the cursor offset to identify the active argument. Bash and PowerShell preserve spaced values as one argument. Bash handles the colon in host:80, and PowerShell suppresses filename fallback when the callback requests it.

### How to validate

- Smoke with `app dep production` and the cursor after `dep`. Expect `deploy` and no commands from unmapped endpoints.
- Smoke with a callback returning `two words`, `host:80` and `:4`. Expect one argument for the spaced value, no duplicate host prefix after `host:8`, and no PowerShell file suggestions for unmatched input.
- `./bin/dev build` passed.
- Ran `./bin/dev test tests/timewarp-nuru-tests/completion/{completion-27-endpoint-protocol,completion-30-bare-bash}.cs` sequentially in one call.
  - `completion-27-endpoint-protocol.cs` passed 14/14.
  - `completion-30-bare-bash.cs` passed 4/4 with pwsh installed.
- Also verified the callback received `__complete 1 app host:8` and Bash replied `80` both with and without bash-completion. PowerShell 7.7.1 TabExpansion2 returned the quoted value, the colon value and zero file matches.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 notices about another active task, live-task store access and unmatched written paths.

## Review

- Round 1: Blocked — open M1, M2, M3
