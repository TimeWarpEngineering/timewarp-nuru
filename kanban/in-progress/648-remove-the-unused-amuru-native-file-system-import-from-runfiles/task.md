# Remove the unused Amuru Native FileSystem import from runfiles

## Description

Amuru task 200 removes the TimeWarp.Amuru.Native.FileSystem namespace. The unused global import in runfiles/Directory.Build.props (line 15) would cause CS0234 on the next Amuru upgrade. Remove it while the current package is still pinned.

## Checklist

- [ ] Delete the TimeWarp.Amuru.Native.FileSystem Using entry from runfiles/Directory.Build.props.
- [ ] Verify runfiles/aot-benchmark.cs and runfiles/generate-internals-visible-to.cs compile without the import.

## Session

- Created: 2630231 (2026-12-26)

## Notes

TimeWarpEngineering/timewarp-amuru task 200, review round 1 M1. Include both runfiles in CI compilation so future package upgrades catch stale imports.
