# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5a4285a8123b8681b471293abdd51b59df56ee28..72619d2d1b62417c5008cbeccb2064a5ef80706e
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: documentation/user/reference/builder-api.md:254

Opportunity (documentation drift). The user reference still documents APIs this change deletes, although Results says the guides no longer recommend them. Trigger (produced): a reader or agent follows the current builder reference. Lines 252-259 present AppContext.EntryPointFilePath(), AppContext.EntryPointFileDirectoryPath(), Path.EntryPointFilePath() and Path.EntryPointFileDirectoryPath() as available. Line 39 lists `.Map(configureRoute)`, the deleted delegate overload. documentation/developer/reference/glossary.md:371-372 defines a Type Converter Registry built on the deleted ITypeConverterRegistry interface. Impact: code copied from the Path or Map(configureRoute) text does not compile, and the AppContext members no longer come from TimeWarp.Nuru. Fix: delete the Path sentences; either delete the AppContext text or say those two members come from TimeWarp.Amuru (`using TimeWarp.Amuru`); delete the `.Map(configureRoute)` row; reword the glossary entry to say custom converters implement IRouteTypeConverter and are registered at compile time with AddTypeConverter, with no registry interface. Leave dated history alone (releases-2025.md, the benchmark analyses, the 2025 completion design). Recurrence: search documentation/ for each removed public member name in the same change that deletes it.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:109

Opportunity. The breaking removal of public API is not in the changelog. The Unreleased section already has a `### Removed` list that records removals of this kind (DestructiveAttribute and OpenWorldAttribute, and the UseLogging family marked BREAKING), but this change adds nothing to it. Trigger (produced): the next release notes are read from Unreleased. Impact: consumers are not told that TypeConverterRegistry, ITypeConverterRegistry, CompiledRouteBuilder, NestedCompiledRouteBuilder, ExecutionStrategy, SuppressNuruInvokerGenerationAttribute, NuruTestContext, AddReplOptions, the Map(Func<NestedCompiledRouteBuilder<...>>) overloads, PathExtensions and AppContextExtensions are gone, or what replaces them. The existing Unreleased bullet on interface parameter renames also still tells readers about `ITypeConverterRegistry.RegisterConverter` `converter` to `routeTypeConverter`, an interface that no longer exists. Fix: add one BREAKING bullet under `### Removed` that names these types and members and their replacements (AddRepl, AddTypeConverter with IRouteTypeConverter, Map(string), TimeWarp.Amuru for the AppContext members, TestTerminalContext for capturing test output), tagged (685), and drop the ITypeConverterRegistry clause from the rename bullet. Recurrence: a public API diff check in the PR gate that requires a changelog entry when a public type or member disappears (proposed, not existing).

## Reviewer summary

Round 1 review of task 685 at 72619d2d1. The code deletion is correct and complete, and it matches the task and the implementer's restatement, so there is no misread to record. No live source, test, sample or tool code still references a removed type. I searched the primary (master) checkouts of the org repos for the main type names and found no caller of the removed Nuru APIs. ConfigureHelp no longer runs its lambda, which is safe because nothing read the field it filled. The conversion cases from the two deleted registry tests are covered by routing tests 17, 23, 29, 30 and 44, and the only change to existing routing tests is handler and placeholder names plus one Purpose comment, not assertions.

Two documentation suggestions are open. The user reference builder-api.md still teaches the removed Path and AppContext members and the removed Map(configureRoute) overload, and the glossary still names ITypeConverterRegistry. The changelog's Unreleased section has no entry for the removed public API, and one existing bullet still gives rename advice for the deleted ITypeConverterRegistry.

I ran no build, test or audit. I relied on the implementer's record: a clean build, the six targeted routing files and a clean audit. That record has no full test run, so CI has to supply it. The branch is 14 commits behind master and a trial merge showed no conflict.

## Reviewer detail

fix pass needed for open findings M1, M2
