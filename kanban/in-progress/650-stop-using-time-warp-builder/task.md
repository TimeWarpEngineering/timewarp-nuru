# Stop using TimeWarp.Builder

## Description

`TimeWarp.Builder` holds two small interfaces, `IBuilder<T>` and `INestedBuilder<T>`. The builders here implement them, and nothing takes a builder as one of these interfaces. The package is being retired, so remove the interfaces from the builders and drop the dependency.

## Evidence

Read on 2026-12-26 in `master`:

- `Directory.Packages.props:26`, `source/timewarp-nuru/timewarp-nuru.csproj:34` and `source/timewarp-nuru/global-usings.cs:45`
- `IBuilder<T>`: `builders/compiled-route-builder.cs:26` and `repl/key-bindings/key-binding-builder.cs:18`
- `INestedBuilder<T>`: `builders/group-builder.cs:18`, `builders/group-endpoint-builder.cs:21`, `builders/nested-compiled-route-builder.cs:22` and `repl/key-bindings/nested-key-binding-builder.cs:16`

## Checklist

- [ ] Search again for code that uses `IBuilder<>` or `INestedBuilder<>` as a type: a parameter, a field, a constraint, a cast or a pattern. If there is one, stop and write it in `work.md` before going on.
- [ ] Remove the interfaces from the builder declarations. Keep every `Build()` and `Done()` method and what it returns.
- [ ] Remove the package reference, its version, the global `using` and every sentence that names the package.
- [ ] Build and run the tests and the samples.

## Constraints

- Add no replacement interface of our own.
- Do not cut a release here.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Decision on RR-core-03 of the repository review in TimeWarpEngineering/timewarp-builder#030: retire the package. TimeWarpEngineering/timewarp-builder#031 finishes the retirement.
