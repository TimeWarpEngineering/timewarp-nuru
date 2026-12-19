# Move Nuru pilot files to the TimeWarp vendor namespace

## Description

Move the three files migrated by Nuru 630-003 into the TimeWarp vendor layout once local, CI and linked-worktree consumers support both layouts. Coordinate with Flow 270 and Ganda 898.

## Depends on

- 632

## Checklist

- [x] Confirm compatible DevCli and Ganda builds are available and used by every environment that reads or audits these files. Verify support for comparing the audit baselines across the rename.
- [x] Move only `.tools/devcli/dev.jsonc` to `.tools/timewarp/dev-cli/dev.jsonc`, and `.tools/ganda/audit/{line-cap-baseline,suppression-baseline}.json` to the same filenames under `.tools/timewarp/ganda/audit/`. Preserve the file bytes and verify effective config and audit ratchets.
- [ ] Verify clean and linked-worktree discovery, CI and green-key classification, local and hosted audit, and attestation. Exercise rollback to the pilot paths and record both environments and results.

## Notes

The cutover waits for compatible consumers, including Ganda 898 support. No other directories or hooks move. This task does not release packages or roll out to other repositories.

## Session

- Created: 01a28455-2b40-7342-9e3f-819cb5b0f165 (2026-12-19)
