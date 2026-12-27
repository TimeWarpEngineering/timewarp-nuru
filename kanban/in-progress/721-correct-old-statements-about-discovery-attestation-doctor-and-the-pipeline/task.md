# Correct old statements about discovery, attestation, doctor and the pipeline

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-core-10:** One Design region and one sample describe the old generator.
- [x] **RR-devcli-04:** Doctor requires the GitHub Packages feed in repositories that do not use it.
- [x] **RR-devcli-16:** Documentation drift: the attestation option has two names.
- [x] **RR-ci-tool-14:** Documentation drift: build and release text describes an older pipeline.

## What to do

- **Confirm first:** core-10 and the devcli-04 sentence.
- Correct the Design region in `nuru-route-attribute.cs` and the sample `endpoint-discovery-basic.cs`.
- The option is `--attestation`, not `--attestation-mode`.
- `check-version` and `release` need no token in a repository that uses only nuget.org. The rest of devcli-04 is task 723.
- Correct the three texts of ci-tool-14.

## Findings

### RR-core-10

- **Where:** `attributes/nuru-route-attribute.cs:14-15`; `type-conversion/boolean-converter.cs:7-10`;
`telemetry/telemetry-behavior.cs:10`; `samples/endpoints/13-discovery/endpoint-discovery-basic.cs:13-16`
- **Fix:** correct the four texts. For the last claim in the code, `Stopwatch.GetTimestamp()` would also make it
  closer to true.

### RR-devcli-04

- **Where:** `services/dev-doctor-nuget-checks.cs:12-19`; `:153-183`; `:257-276`
- **Fix:** correct that sentence now. Limiting the checks needs a Design change; see Open decisions.

### RR-devcli-16

- **Where:** `services/dev-cli-config-locator.cs:10`; `source/timewarp-nuru-devcli/dev-config.md:10`;
`source/timewarp-nuru-devcli/dev-doctor.md:73`
- **Fix:** correct the three places.

### RR-ci-tool-14

- **Where:** `dc/endpoints/build-command.cs:8-10`; `documentation/developer/guides/releasing.md:42-52`;
`.agent/local/nuru-specific.md:93`
- **Fix:** correct the three texts.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-core-10, RR-devcli-04. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T69 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
