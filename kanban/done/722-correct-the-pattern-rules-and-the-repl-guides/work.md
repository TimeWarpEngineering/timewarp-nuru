## Session

- Implementation: task 722, Codex, uncapped (2026-12-27 UTC)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:05:15Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session d7a9ac1e-df15-4e19-b093-251b577307c0, max-turns 120, artifacts verdict.json — 2026-12-27T15:08:23Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T15:11:19Z

## Goal (implementer restatement)

Correct the pattern rules and the REPL guides
- **RR-parsing-16:** Documentation drift: the pattern rules and the parsing readme.
- **RR-repl-19:** Documentation drift: the REPL guides.
- **Confirm first:** repl-19, as corrected. The key table on the page is the Default table.
- Do it after the code it describes has settled. Generate the key page from the table in task 704.
- **Where:** `documentation/user/features/analyzer.md:55-106`; `documentation/user/features/auto-help.md:139`, `:318-326`; `documentation/developer/design/resolver/specificity-algorithm.md:7-19`; `timewarp-nuru-parsing/readme.md:3-28`
- **Fix:** edit the documents after findings 01, 13 and 15 are settled. Delete the readme or reduce it to one paragraph.
- **Where:** `documentation/user/guides/using-repl-mode.md:182`; `documentation/user/features/repl-key-bindings.md:63`; `:77-82`; `:109`
- **Fix:** correct the two pages. Do the Alt rows after RR-repl-04, and generate the page once RR-repl-15 leaves one table.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-repl-19. If it does not hold in the current code, drop that part and say so in `work.md`.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- Task 701 already corrected the analyzer examples. A missing closing brace produces NURU_P002, an extra closing brace NURU_P006, and an unresolved identifier such as `integer` NURU_S010. Task 677 preserves the punctuation in the help examples. Keep those examples and clarify what readers should expect.
- Task 700 left the parser internal. Generated dispatch uses RouteForm and SegmentDefinition, while the test compiler retains the old scale.
- Confirmed RR-repl-19 against ReplHistory and the task 704 catalog. The custom path passes through unchanged. Default still claimed universal support and Emacs still promised plain arrows. Dropped the obsolete Alt-row complaint because task 658 already documented the Linux alternatives. The catalog also includes the original punctuation bindings for terminals that deliver them.

### Regenerate the comparison

Run the following temporary C# file from the repository root with `dotnet run --file generate722.cs`. Replace the text between the catalog markers with the output starting at the first category heading. Remove the temporary file afterward.

```csharp
#:project source/timewarp-nuru/timewarp-nuru.csproj
using TimeWarp.Nuru;

var profiles = KeyBindingCatalog.ProfileNames;
var bindings = profiles.SelectMany(profile => KeyBindingCatalog.List(profile).Select(row => (profile, row)));
foreach (var category in bindings.GroupBy(b => b.row.Category))
{
  Console.WriteLine($"### {category.Key}\n");
  Console.WriteLine($"| Action | {string.Join(" | ", profiles)} |");
  Console.WriteLine("|---|" + string.Concat(profiles.Select(_ => "---|")));
  foreach (var action in category.GroupBy(b => b.row.Function).OrderBy(a => a.Key, StringComparer.Ordinal))
  {
    var cells = profiles.Select(p => string.Join(", ", action.Where(b => b.profile == p).Select(b => $"`{b.row.Key}`").DefaultIfEmpty("—")));
    Console.WriteLine($"| {action.First().row.Description} | {string.Join(" | ", cells)} |");
  }
  Console.WriteLine();
}
```

## Results

The route guide now explains how generated dispatch scores each route form, with worked examples for options, flags and catch-alls. The analyzer and help pages clarify brace diagnostics, type names and punctuation. The parsing readme describes its internal role in one paragraph. The REPL guide resolves the history path under the user's home directory. The key reference compares all four built-in profiles from the task 704 catalog and explains Emacs navigation and Linux terminal differences.

### Review

- Disposition: accepted-exceptions after two rounds with one general reviewer (effort 2, then effort 1). Final counts: 0 open, 1 nit fixed, 1 nit wontfix.
- M1 (fixed): design principle 2 in `specificity-algorithm.md` was wrong for endpoint classes. The fix pass now states both the fluent and the endpoint rule, and round 2 confirmed it against the extractors.
- M2 (wontfix): `route-pattern-anatomy.md:127` still says typed routes match before untyped ones. This card does not name that page, so it needs a separate task.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/` and `review/disposition.md`.

### How to validate
- Smoke — Compare design principle 2 with the fluent examples in the score table and the endpoint extractors in `endpoint-extractor.properties.cs` and `endpoint-extractor.option-attributes.cs`.
- Expect — Fluent patterns use `?`. A nullable `[Parameter]` is optional. An `[Option]` defaults to optional unless `IsRequired = true`. Confirmed for M1 in the fix pass.

- Smoke — Compare the score table with `SegmentDefinition.SpecificityContribution` and sum each example as `RouteForm` does. Check the brace and description examples against the parser.
- Expect — `git commit --message {msg}` scores 2075. Both `delay {ms:int}` and `delay {duration}` score 1100. Missing and extra braces give NURU_P002 and NURU_P006 respectively. The help text retains parentheses and slashes.
- Smoke — Regenerate the catalog comparison as described above and compare it with the marked section. Inspect the history path example.
- Expect — The comparison matches all 62 actions and 261 bindings (Default 82, Emacs 72, Vi 56, VSCode 51). Emacs has no plain arrows. Default and Emacs include Alt+P, Alt+N and Alt+M. The history example resolves the home directory without relying on tilde expansion.
- Catalog generation and comparison passed, including per-profile uniqueness and checks for the arrow and Alt bindings. The new source links resolve.
- No test files or production code changed. No file-based test gate applies.
- `./bin/dev build` passed for all seven projects on both the initial and M1 fix passes.
- `ganda repo audit --fix` passed on both the initial and M1 fix passes with 47 checks, no failures and three warnings covering concurrent tasks, a failed task-store read and 84 unmatched paths.
