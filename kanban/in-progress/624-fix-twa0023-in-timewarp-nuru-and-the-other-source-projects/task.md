# Fix TWA0023 in timewarp-nuru and the other source projects

## Description

Task 610 split the TimeWarp.SourceGenerators 1.0.0-beta.21 cleanup into follow-up tasks.
This one fixes TWA0023 in the shipped packages:

| Folder | TWA0023 (task 610 count) |
|---|---|
| `source/timewarp-nuru` | 436 |
| `source/timewarp-nuru-daemon` | 101 |
| `source/timewarp-nuru-mcphost` | 96 |
| `source/timewarp-nuru-parsing` | 75 |
| `source/timewarp-nuru-build` | 72 |
| `source/timewarp-nuru-search` | 50 |
| `source/timewarp-nuru-mcp` | 43 |
| `source/timewarp-nuru-devcli` core | measure it (content is already clean, task 609) |

TWA0023 has no code fix. Rename each identifier so it ends with its type stem.
`[TypeStemIdentifier("reason")]` is the analyzer's own opt-out. Use it only where an outside
contract fixes the name (a serialized name, or a framework member the rule does not already
skip), and list each use under Results. No `#pragma`, `<NoWarn>` or `.editorconfig` change.

Renames change public names in `TimeWarp.Nuru` packages. List each renamed public member
(old name, new name) in `documentation/changelog/betas-2026.md` under the next beta, and in
the package readme where the readme names it. The packages are on `4.0.0-beta.*`, so this is
not the stable-package exception. Update samples and docs that use a renamed member.

## Requirements

- Zero TWA0023 diagnostics in the folders above with the rule at `warning`.
- Every renamed public member is listed (old, new) in the changelog, and samples and docs use the new names.
- `./bin/dev build` passes; tests that cover the touched code pass.

## Checklist

- [ ] Zero TWA0023 diagnostics in the folders above with the rule at `warning`.
- [ ] Every renamed public member is listed (old, new) in the changelog, and samples and docs use the new names.
- [ ] `./bin/dev build` passes; tests that cover the touched code pass.
- [ ] `cd tests/devcli-consumer-check && dotnet build` is clean before pushing. It builds the DevCli content without the repo `.editorconfig` against the renamed source, so a rename the content uses, or a rule the repo silences (TWA0023 broke 611's first CI run), fails there. Do not suppress rules in the content.

## Depends on

- 620
- 621

## Session

- Created: 1882073 (2026-12-08)

## Notes

- Split from task 610 (2026-12-09). Task 610 fixed TWA0054 and removed its opt-out.
