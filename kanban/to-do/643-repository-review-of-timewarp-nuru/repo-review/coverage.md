# Coverage

`an/` stands for `source/timewarp-nuru-analyzers/`. A row marked "pending" has not been reviewed yet.
Its paths are in `scope.md`, Boundaries. Files read there only to check an `emit` finding do not count
as coverage.

| Area | Boundary | Status | Reason |
|------|----------|--------|--------|
| `an/generators/emitters/` | emit | examined | every file read |
| `an/generators/nuru-generator*.cs` | emit | examined | every file read |
| `an/generators/dependency-graph-builder.cs` | emit | examined | read in full |
| Emitted output, nuru `artifacts/generated/dev.cs/` | emit | sampled | about 550 of 10,524 lines, file dated 2026-12-22 |
| Emitted output, four ganda editions | emit | sampled | targeted searches; built with Nuru 4.0.0-beta.26, dated 2026-12-18 and 2026-12-22 |
| Generator, completion, routing and daemon tests | emit | sampled | read or searched only where a finding needed them |
| All paths of `extract` | extract | skipped | pending: boundary not reached yet |
| All paths of `core` | core | skipped | pending: boundary not reached yet |
| All paths of `hosts` | hosts | skipped | pending: boundary not reached yet |
| All paths of `parsing` | parsing | skipped | pending: boundary not reached yet |
| All paths of `package` | package | skipped | pending: boundary not reached yet |
| All paths of `repl` | repl | skipped | pending: boundary not reached yet |
| All paths of `devcli` | devcli | skipped | pending: boundary not reached yet |
| All paths of `gen-model` | gen-model | skipped | pending: boundary not reached yet |
| All paths of `ci-tool` | ci-tool | skipped | pending: boundary not reached yet |
| All paths of `surface` | surface | skipped | pending: boundary not reached yet |
