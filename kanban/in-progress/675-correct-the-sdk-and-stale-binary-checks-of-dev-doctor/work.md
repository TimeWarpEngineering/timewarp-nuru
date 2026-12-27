## Goal (implementer restatement)

Correct the SDK and stale-binary checks of `dev doctor`.
- RR-devcli-02: A `global.json` without `sdk.version` passes. Only a file that does not parse fails.
- Return the two cases as different values, not one null.
- RR-devcli-05: Compare the binary with `Directory.Packages.props`, `Directory.Build.props` and `global.json` too.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Session

Verified both findings in the claimed worktree. The reader returns null for both cases and freshness checks only tools/dev-cli. Use the card's smallest fix within DevCli.

## Results

`dev doctor` now lets the .NET host select an SDK when a valid `global.json` omits `sdk.version`. Malformed JSON still gets a file repair message. The stale binary warning names the newest input across the CLI sources and the root `Directory.Packages.props`, `Directory.Build.props` and `global.json`.

### How to validate

- `./bin/dev build` passed.
- Smoke with `./bin/dev test tests/timewarp-nuru-tests/devcli/doctor-03-checks.cs` passed all 15 tests.
- Expect the reader to accept an empty SDK object and an MSBuild-only file without a version request, reject malformed JSON, and retain explicit version and roll-forward details. Each root input newer than the binary should trigger a warning naming that file with a local fix.
- `ganda repo audit --fix` passed 47 checks with 0 failures and 3 advisory results covering another live task, a task store read failure and 104 unmatched paths.
