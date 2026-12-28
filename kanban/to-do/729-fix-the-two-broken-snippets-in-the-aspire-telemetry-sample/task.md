# Fix the two broken snippets in the Aspire telemetry sample

## Description

The consumer check of TimeWarp.Nuru 4.0.0-beta.33 passed (45 of 45) and reported two snippets in `samples/aspire-otel/overview.md` that do not compile against the package.

## Checklist

- [ ] `samples/aspire-otel/overview.md:26-40`: the section says that `NuruAppBuilder` implements `IHostApplicationBuilder`. No file under `source/` mentions that interface. Confirm it, then remove or correct the section and its snippet (`AddMyCustomDefaults`, CS1061). Correct every other page that makes the same claim.
- [ ] `samples/aspire-otel/overview.md:136`: this is Aspire AppHost code, and `builder.Build().RunAsync()` is Aspire's method. The check compiles it as Nuru code and reports CS7036. Confirm it, then make the check skip or correctly compile AppHost snippets (`skills/tw-nuru-verify/`), instead of changing correct code.
- [ ] Run the docs part of `skills/tw-nuru-verify/scripts/nuru-consumer-check.sh` again: no doc defects.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

The release steps ask for a docs card when the check reports doc defects. They do not hold the release. The summary is in the release notes of v4.0.0-beta.33.
