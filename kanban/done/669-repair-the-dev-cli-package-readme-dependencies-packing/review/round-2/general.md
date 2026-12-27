# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 00680f2b0e77675084fa4d6d62bcf5ac251c83f4..77ee1b2143cde6cd1ff213eec311277882b73db6
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/timewarp-nuru-devcli/migration-notes.md:7

Opportunity (documentation drift). The migration notes did not mention the new version floors, so a repo with older direct pins (for example Roslynk) would hit NU1605 on upgrade with no explanation. Fixed: the 'Next release after 4.0.0-beta.31' section now names all five declared dependencies, says older direct pins fail restore with NU1605, and tells consumers to match TimeWarp.Nuru to DevCli's version and raise other outdated pins to at least the versions DevCli requires. This matches the beta.32 nuspec. Recurrence: none needed; restore enforces the floors.

### M2 — Severity: nit — Status: wontfix

- Location: source/timewarp-nuru-devcli/readme.md:430

Violation, constructed. The readme says NuGet restores TimeWarp.Nuru through DevCli, which can read as if no direct Nuru reference is needed. Trigger (constructed): a project references only TimeWarp.Nuru.DevCli; all 28 org dev CLIs found in round 1 reference TimeWarp.Nuru directly. Impact: the nuspec excludes Build assets, so TimeWarp.Nuru.targets is not imported and its GenerateNuruJsonContext step does not run. Fix if ever needed: add a readme line telling consumers to keep a direct TimeWarp.Nuru reference. Rationale: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta from 00680f2b0 to 77ee1b214. Its only product change is migration-notes.md. The new paragraph covers everything M1 asked for and agrees with the packed beta.32 nuspec and the central package versions. The re-wrapped paragraphs keep their meaning. I also re-read the csproj diff against the task and the goal restatement: both still match, so there is no misread to record. The recorded results cover the fix. The master commits this branch lacks do not touch source or the central package versions. M1 is fixed, M2 stays wontfix as a constructed trigger, and there are no new findings.
