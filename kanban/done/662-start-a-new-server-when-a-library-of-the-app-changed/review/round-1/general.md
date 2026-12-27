# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7875e46d9bbab1e6d4f1d615c9b9cd404b783fde..742709ff185f9304d622c93dd4c59798b49fe5bb
- Round: 1
- Axis: general
- Reviewer: reviewer-grok (grok-4.7)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the branch diff from master (merge-base 7875e46d9) through 742709ff: GetBuild in nuru-daemon-paths.cs, the Design region, ResolveSocketPath's unchanged fixed-socket path, and Should_select_a_new_socket_when_only_an_app_library_changes. IncludeAppAssemblies keeps the entry-only id when TRUSTED_PLATFORM_ASSEMBLIES is missing, empty, or has no path under BaseDirectory, and otherwise appends a 32-hex SHA-256 of the sorted app-local paths and UTC ticks. The base directory is given a trailing separator before the prefix check, so a sibling directory is excluded. Default sockets already hash the full build id, and a fixed SocketPath still returns before GetBuildId. The server stores the id at start and the client recomputes it, so the next process after a library rewrite uses a new socket. The test pins an unchanged entry, an external path, list order, a one-minute write-time change, and a different default socket, and it restores AppContext in finally. Recorded results cover ./bin/dev build, all 11 tests in daemon-01b-server-build-identity.cs, and ganda repo audit --fix with zero failures. served-apps.md still matches the code: a rebuild uses a new socket, and status still prints the entry file and its write time. No finding.
