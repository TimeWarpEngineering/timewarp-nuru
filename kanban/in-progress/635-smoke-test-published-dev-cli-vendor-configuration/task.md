# Smoke test published DevCli vendor configuration

## Description

Add a focused runtime consumer test for the DevCli vendor path introduced by Nuru #469 and adopted by #470. The existing hosted DevCli consumer check compiles the embedded source, and repository-level tests cover discovery logic. Verify the packaged DevCli actually honors the vendor config when a consumer invokes it.

## Checklist

- [ ] Add the smoke check to the local release consumer harness using the version on the requested NuGet feed, the harness's clean scratch environment, and a minimal consumer project. Exercise a deterministic observable configuration behavior from `.tools/timewarp/dev-cli/dev.jsonc`; the legacy and pilot files should be absent.
- [ ] Verify the smoke against freshly packaged candidate bytes without requiring that candidate to be published first. Preserve existing support for verifying older releases whose DevCli predates vendor-path support, and include the new smoke outcome in the generated release summary.
- [ ] Update the local verification skill to document the new check and coverage. Keep existing source-level and hosted compile coverage in place.
- [ ] Run the normal product gates. The release-readiness walk's normal ganda audit --fix carries the next beta version per released-version. Record how to validate in work.md.

## Notes

This task closes the published-runtime coverage gap. Release is performed by the release operator once master CI passes. Preserve the current package set and vendor layout.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-19)
