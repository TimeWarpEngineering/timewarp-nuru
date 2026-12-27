## Session

- Implementation under ganda task work 705, 2026-12-27.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T12:58:30Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 71bcd58e-72a8-4472-b6cc-93f888c1e247, max-turns 200, artifacts verdict.json — 2026-12-27T13:00:26Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T13:03:26Z

## Goal (implementer restatement)

- RR-repl-17: Delete dead REPL and completion code.
- Confirm first against challenge/drift-1/rr-repl-17.md and drop any part that no longer holds.
- Delete NestedKeyBindingBuilder, KeyBindingBuilder, IKeyBindingBuilder and KeyBindingResult.
- Delete MultilineBuffer.InsertCharacter, DeleteCharacterBefore, DeleteCharacterAt, MoveCursorLeft and MoveCursorRight.
- Delete MoveCursorToLineStart, MoveCursorToLineEnd, MoveCursorToStart, MoveCursorToEnd, TotalLength, GetFullText(string), CurrentLine and tests that only call the deleted API.
- Delete InitializeMultilineFromSingleLine.
- Delete unread SyntaxColors constants CommentColor, ContinuationPromptColor, EmphasisColor, ErrorColor, InlinePredictionColor, ListPredictionColor, ListPredictionSelectedColor, ListPredictionTooltipColor, MemberColor, SelectionColor, TypeColor and VariableColor.
- Delete CompletionContextCreated, HistoryNavigation, HistoryEntryLoaded and CommandRecognitionChecked.
- Delete EditMode.MenuComplete, ReplTokenType.Command and CompletionType.Custom.
- Delete ShowHistoryAsync, ClearHistoryAsync, ClearScreenAsync and GetCommands.
- Delete CurrentReplSession together with its assignment and its self-clear.
- Remove the discarded appName parameter from EnableCompletion.
- Keep EmptyShellCompletionProvider. Change only what this card names and stop before a release.
- Fix M1–M4 by correcting the completion references, documenting the breaking removals and updating both Design comments.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Checked task 643's corrected RR-repl-17 list against source, tests and samples. Dropped InitializeMultilineFromSingleLine because it is already absent. ReplOptions.KeyBindingProfile now takes IKeyBindingProfile directly. KeyBindingResult still cannot supply one, and there is no nested builder construction site.
- Removed the generator coverage test's exclusion for the deleted builder interface. Preserved mixed tests by checking cursor positions against GetFullText().Length.
- Command coloring still uses argument recognition. History uses synchronous commands. The generated fallback still references EmptyShellCompletionProvider in interceptor-emitter.builtin-routes.cs.
- Removing public members and changing both EnableCompletion signatures breaks binary compatibility. Repository callers use the default or configure callback.

## Results

Removed the unused REPL key binding builders, multiline editing helpers, session state, logging delegates, colors and enum values. Removed the ignored application name from both completion overloads and kept the generated empty provider. Retained regression coverage for custom profiles, newline normalization and cursor mapping.

### Review

- Round 1 (effort 3, axis general) reviewed 7dabe0446. The restatement matches the task. Open: 2 suggestions (M1, M2), 2 nits (M3, M4). The fix pass corrected both completion references (M1), documented the breaking changes and removed stale rename guidance (M2), and corrected the completion and multiline Design comments (M3, M4).
- Round 2 (effort 1, axis general) reviewed the fix delta at da4d8ac63. M1, M2, M3 and M4 are fixed, with no new findings.
- Final counts: 0 open, 4 fixed (2 suggestions, 2 nits), 0 wontfix. Disposition: clean.
- Findings are in `review/round-1/` and `review/round-2/`. The budget is in `review/review-framework.md`.

### How to validate

- Smoke — run `./bin/dev build`, then pass the six paths below together to `./bin/dev test`.
- Expect custom key profiles to load, CRLF input to map to LF positions, recognized commands to retain their color and shell completion directives to honor registered sources.
- `./bin/dev build` passed after removing a leftover fragment of TotalLength.
- `tests/timewarp-nuru-tests/generator/generator-83-builder-coverage.cs` passed 5/5.
- `tests/timewarp-nuru-tests/repl/repl-24-custom-key-bindings.cs` passed 12/12.
- `tests/timewarp-nuru-tests/repl/repl-31-multiline-buffer.cs` passed 15/15.
- `tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs` passed 5/5.
- `tests/timewarp-nuru-tests/repl/repl-08-syntax-highlighting.cs` passed 9/9.
- `tests/timewarp-nuru-tests/completion/completion-29-directive.cs` passed 11/11.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices covering another live kitchen, a task-store read and unmatched paths.

#### Round 1 fixes

- Smoke — compare both completion references with the overloads and check the Unreleased migration notes. Expect only the optional configure callback and no rename advice for removed APIs. Searches confirmed both.
- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-tests/repl/repl-31b-multiline-buffer-editing.cs` passed 5/5.
- `ganda repo audit --fix` passed 47 checks with zero failures and three notices about other live tasks, a task-store read failure and unmatched paths.
