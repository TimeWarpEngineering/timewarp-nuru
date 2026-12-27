# Delete the runtime API from before the generator

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-core-01:** Constructed: Path.EntryPointFilePath() returns the path of a Nuru source file.
- [ ] **RR-core-02:** Constructed: three public entry points stopped working when the generator took over.
- [ ] **RR-core-07:** The runtime route and conversion model from before the generator is still shipped.

## What to do

- **Confirm first:** core-07. Search the org repositories once more for each type.
- Move any conversion case that no route test covers to a real route. Then delete the registry, `ExecutionStrategy`, the suppress
  attribute, the unread option members and both compiled route builders.
- Delete the three dead entry points of core-02, `path-extensions.cs` and `app-context-extensions.cs`.
- Keep `BooleanConverter`, the public `HelpOptions` properties, `AddConfiguration` and `CompiledRoute`.

## Findings

### RR-core-01

- **Where:** `extensions/path-extensions.cs:21-27`; `extensions/app-context-extensions.cs:19-26`
- **Fix:** delete `path-extensions.cs`. A parameterless wrapper cannot do this job. Delete
  `app-context-extensions.cs` too: TimeWarp.Amuru, which this package already references, declares the same
  two `AppContext` members (`timewarp-amuru/app-context-extensions.cs:13`). Hypothesis: a file that imports
  both namespaces cannot call them, because the call is ambiguous. One small compile would settle it.

### RR-core-02

- **Where:** `io/nuru-test-context.cs:24-61`; `builders/nuru-app-builder/nuru-app-builder.routes.cs:48-55`,
`:63-68`; `builders/endpoint-builder.cs:99-101`
- **Fix:** delete all three, with `NestedCompiledRouteBuilder`, which nothing can construct after that. This
  also answers the Open Questions in those files.

### RR-core-07

- **Where:** listed below. Callers were searched in `source/`, `tests/`, `tools/`, `samples/`, `benchmarks/` and
the other org repos.
- **Fix:** first move any conversion case that no route test covers from the two registry tests to a real route. Then delete. This also settles the `Map` overload of RR-core-02.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-core-07. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T32 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
