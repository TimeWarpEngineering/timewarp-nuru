# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 00680f2b0e77675084fa4d6d62bcf5ac251c83f4..77ee1b2143cde6cd1ff213eec311277882b73db6
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity (documentation drift). The migration notes did not mention the new version floors, so a repo with older direct pins (for example Roslynk) would hit NU1605 on upgrade with no explanation. Fixed: the 'Next release after 4.0.0-beta.31' section now names all five declared dependencies, says older direct pins fail restore with NU1605, and tells consumers to match TimeWarp.Nuru to DevCli's version and raise other outdated pins to at least the versions DevCli requires. This matches the beta.32 nuspec. Recurrence: none needed; restore enforces the floors.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/timewarp-nuru-devcli/readme.md:430

Violation, constructed. The readme says NuGet restores TimeWarp.Nuru through DevCli, which can read as if no direct Nuru reference is needed. Trigger (constructed): a project references only TimeWarp.Nuru.DevCli; all 28 org dev CLIs found in round 1 reference TimeWarp.Nuru directly. Impact: the nuspec excludes Build assets, so TimeWarp.Nuru.targets is not imported and its GenerateNuruJsonContext step does not run. Fix if ever needed: add a readme line telling consumers to keep a direct TimeWarp.Nuru reference. Rationale: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 review of task 669 at 77ee1b214. The fix pass resolves M1, I found nothing new, and no findings are open.

The only product change since round 1 is `source/timewarp-nuru-devcli/migration-notes.md`. The new paragraph names the five dependencies DevCli now declares. It says older direct pins fail restore with NU1605, and tells consumers to match TimeWarp.Nuru to DevCli's version and raise the other pins. I compared it with the already-built beta.32 package manifest and the central package versions, and they agree. The fix pass also re-wrapped the other paragraphs in that section and shortened one sentence; the instructions mean the same as before.

M2 stays wontfix. It needs a project that references only DevCli, and round 1 found no such org repo.

I did not run the build, tests or audit. The implementer's results record a passing build after the documentation fix. I ran no targeted commands beyond reading files, git history and the package. The branch is 6 commits behind master, but none of those commits touch `source/` or `Directory.Packages.props`.

Org repos with older pins will fail restore when they take the next DevCli. That is intended and now documented. I added the round 2 result and the disposition (accepted-exceptions) to `work.md`, left unstaged.
