# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 17cfb1b0daf3b8d1da647230ccbdf33646cce6e2..e117a5d9c4144c9116623a9efa30e8b382c26fbe
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: documentation/user/features/agent-invocation.md:36

Opportunity (documentation drift caused by this change). The page said the search tool keeps `invocation` in a stored capabilities document, which this task deleted. Fixed in 1069d891f: the page now says `TimeWarp.Nuru.Search` indexes only each endpoint's pattern, description and group path, and does not store `invocation` or include it in search results. This matches the `endpoints` table and `SearchResult` in search-index.cs.

### M2 — Severity: nit — Status: fixed

- Location: changelog.md:77

Opportunity (missing user documentation). The changelog, readme and skill did not explain the one-time index reset or the automatic refresh. Fixed in 1069d891f: the changelog covers the reset, the commands that index tools again, the empty `index rebuild --all` case, the refresh and the public API changes. The readme (line 31) and skills/tw-cli-search/SKILL.md (line 49) describe the comparison of executable time with index time. Each statement matches the code.

### M3 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-search/endpoints/search-query.cs:97

Violation, constructed. A refresh leaves the old entry behind when the upgraded executable reports a different app name. Trigger (constructed): a CLI indexed as `probe` is upgraded in place to a build named `probe2`; round 1 found no org CLI that does this. Impact: `search --cli probe` runs the executable again on every search and still shows the old endpoints. Fix: when the returned name differs from the matched `cliInfo.Name`, clear the old name after indexing the new one. Recurrence: a test in search-07-cli-key.cs that upgrades the fake CLI to a new name. Wontfix rationale: constructed trigger, recorded once; does not block. `nuru index clear --cli <old name>` removes the old entry.

## Reviewer notes

Reviewed the delta from 17cfb1b0d to e117a5d9c. Outside the kanban folder it changes four documentation files and seven lines are added. No code or test changed.

I checked each new statement against search-query.cs, search-index.cs, search-index.query.cs and index-rebuild-command.cs:
- The old index is discarded once: `CreateSchemaAsync` drops the tables only when `user_version` is 0, then sets it to 1.
- The recovery commands work as written: `index rebuild --cli` accepts a path, and `search --cli <executable> <term>` looks the executable up on PATH. The search needs a term, and the changelog command includes one.
- An empty index gives `index rebuild --all` nothing to rebuild: the command prints a message and returns.
- The refresh runs only for `search --cli`, when the executable's last write time is later than the index time. The changelog, readme and skill all say this.
- The API changes match the current signatures: `IndexCliAsync` has no `capabilitiesJson` parameter, `SearchResult` has no `EndpointCapability` property, and `CliInfo.IndexedAt` is a `DateTimeOffset`. A search of the source and docs found no remaining use of `RawJson` or `capabilities_json`.

The skill edit carries the required why-note. The recorded results for the fix pass cover a documentation change. I ran no targeted test command.

Conclusion: M1 and M2 are fixed, M3 stays wontfix, and there are no new findings.
