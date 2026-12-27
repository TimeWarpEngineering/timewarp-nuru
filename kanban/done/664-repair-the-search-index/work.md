## Goal (implementer restatement)

Repair the search index

- **RR-hosts-03:** One missing executable stops index rebuild --all.
- **RR-hosts-04:** index list prints local time and labels it UTC.
- **RR-hosts-06:** A crash during index clear leaves CLIs that look indexed but have no endpoints.
- **RR-hosts-13:** The search index stores JSON that no command reads.
- **RR-hosts-14:** The search index does not notice an upgraded CLI.
- Treat a missing program as "no result" in `CapabilitiesClient`, so that `index rebuild --all` continues.
- Store the index time with its offset. Do this before the next step, which compares it.
- Index a CLI again when its file is newer than the index. Clear both tables in one transaction.
- Drop the two JSON columns that no command prints. The index is a cache and can be rebuilt.
- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Resumed on 2026-12-27 after the CI timeout on PR #494. The prior checks passed.

- Implementation by Codex on 2026-12-27
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T03:34:18Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session abe00602-c298-4913-99b9-38bd297f8033, max-turns 120, artifacts verdict.json — 2026-12-27T03:37:57Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T03:42:17Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T06:59:48Z

## Review

- Round 1: Blocked — open M1, M2
- Fix pass 2 addressed M1 and M2. The invocation guide identifies the indexed fields. The changelog explains the cache reset, recovery commands and public API changes. The readme and search skill describe the executable timestamp check.
- Round 2: Done
- Round 3: Done
## Notes

Confirmed the five findings against the claimed tree. Rebuild already skips unresolved paths, but a process start failure could still escape the client. The missing-program test calls the client directly. The rebuild test also puts a missing entry before a working one.

The first open discards the unversioned cache in a transaction. Re-add previously indexed tools with `index rebuild --cli <path>` or search by executable name on PATH with a search term. Freshness follows the stored executable timestamp. A change to a separate DLL alone can go undetected.

## Results

Search refreshes a CLI when its executable is newer than the indexed UTC timestamp. Rebuilding all CLIs continues after a missing executable, and clearing the index now removes CLIs and endpoints in one transaction. The new cache drops both JSON columns and rebuilds the schema on first use, so existing tools need to be indexed again.

### How to validate

- Smoke — Index a CLI, search by executable and app name, then upgrade its executable and repeat with `--version`. Run `index list` in a non-UTC zone. Remove one of two executables and run `index rebuild --all`.
- Expect — Unchanged searches reuse the cache. The upgrade shows the new version. List shows UTC. Rebuild reports one failure and one success. The rollback test forces the second delete to fail and checks both the endpoint count and full-text search.
- `./bin/dev build` passed after correcting analyzer naming and using a fixed SQL batch.
- `TZ=Asia/Bangkok ./bin/dev test tests/timewarp-nuru-search-tests/search-0{2,3,5,6,7}-*.cs` ran sequentially. After fixing lambda names in 03 and 06, `TZ=Asia/Bangkok ./bin/dev test tests/timewarp-nuru-search-tests/search-0{3,6}-*.cs` passed.
- `search-02-version-formatter.cs` passed 4 tests.
- `search-03-search-index.cs` passed 13 tests.
- `search-05-search-query-output.cs` passed 4 tests.
- `search-06-index-rebuild-path.cs` passed 4 tests.
- `search-07-cli-key.cs` passed 8 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 104 unmatched written paths.

#### Fix pass 2

- `./bin/dev build` passed.
- `./bin/dev test tests/timewarp-nuru-search-tests/search-07-cli-key.cs` passed all 8 tests.
- `ganda repo audit --fix` passed 48 checks with zero failures. Warnings covered one unreadable live task and 104 unmatched paths.

#### Resume after CI timeout

Moved the two search entries within Unreleased → Changed. A three-way preview against `origin/master` at `4e8d0bb65` preserved every upstream entry and added only those two lines.

- `./bin/dev build` passed.
- `TZ=Asia/Bangkok ./bin/dev test tests/timewarp-nuru-search-tests/search-0{2,3,5,6,7}-*.cs` passed sequentially.
- `search-02-version-formatter.cs` passed 4 tests.
- `search-03-search-index.cs` passed 13 tests.
- `search-05-search-query-output.cs` passed 4 tests.
- `search-06-index-rebuild-path.cs` passed 4 tests.
- `search-07-cli-key.cs` passed 8 tests.
- `ganda repo audit --fix` passed 47 checks with zero failures and three warnings covering another live walk, an unreadable task and 104 unmatched paths.

### Review disposition

- Rounds: 3. Roster `general`; effort 2 in round 1, effort 1 in rounds 2 and 3. Round 3 covered the changelog move after the CI timeout and found nothing new.
- Outcome: `accepted-exceptions`, 0 open.
- Final counts: suggestion 1 fixed (M1); nit 1 fixed (M2) and 1 wontfix (M3); no bugs.
- M3 (nit, wontfix, constructed trigger): when an upgraded executable reports a different app name, the entry under the old name stays in the index. No org CLI was found that does this. `nuru index clear --cli <old name>` removes the entry.
- Files: `review/review-framework.md`, `review/round-3/merged.md`, `review/disposition.md`.
