# RR-surface-11 by grok-4.7 (reviewer-grok)

RR-surface-11 Uphold
`tests/ci-tests/Directory.Build.props:63-189` is one handwritten exclude list of 54 files. `tests/ci-standalone/run-standalone-tests.cs:50-109` is a second list. Every excluded file is on the second list. The only extras are `generator-19-group-filtering.cs`, `generator-20-parameterized-service-constructor.cs`, and `auto/operation-endpoint-dispatch.cs`, the three files that run in both phases. Nothing reads the props list into the array. The Design at `:14-33` restates reasons and already omits `release-04-pipeline.cs`, `check-version-07b-endpoint-declared-feeds.cs`, and `telemetry-04-otlp-endpoint-paths.cs`, which are on both lists. That lag supports deleting the handwritten reasons. It does not change the trigger: a file added only to the exclude list never runs, and CI stays green. The remedy still holds: the runner should read the props list and keep those three dual-phase files as the only extras.


Status: complete
