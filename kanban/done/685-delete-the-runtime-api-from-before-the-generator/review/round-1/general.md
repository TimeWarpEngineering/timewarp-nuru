# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 5a4285a8123b8681b471293abdd51b59df56ee28..72619d2d1b62417c5008cbeccb2064a5ef80706e
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: documentation/user/reference/builder-api.md:254

Opportunity (documentation drift). The user reference still documents APIs this change deletes, although Results says the guides no longer recommend them. Trigger (produced): a reader or agent follows the current builder reference. Lines 252-259 present AppContext.EntryPointFilePath(), AppContext.EntryPointFileDirectoryPath(), Path.EntryPointFilePath() and Path.EntryPointFileDirectoryPath() as available. Line 39 lists `.Map(configureRoute)`, the deleted delegate overload. documentation/developer/reference/glossary.md:371-372 defines a Type Converter Registry built on the deleted ITypeConverterRegistry interface. Impact: code copied from the Path or Map(configureRoute) text does not compile, and the AppContext members no longer come from TimeWarp.Nuru. Fix: delete the Path sentences; either delete the AppContext text or say those two members come from TimeWarp.Amuru (`using TimeWarp.Amuru`); delete the `.Map(configureRoute)` row; reword the glossary entry to say custom converters implement IRouteTypeConverter and are registered at compile time with AddTypeConverter, with no registry interface. Leave dated history alone (releases-2025.md, the benchmark analyses, the 2025 completion design). Recurrence: search documentation/ for each removed public member name in the same change that deletes it.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:109

Opportunity. The breaking removal of public API is not in the changelog. The Unreleased section already has a `### Removed` list that records removals of this kind (DestructiveAttribute and OpenWorldAttribute, and the UseLogging family marked BREAKING), but this change adds nothing to it. Trigger (produced): the next release notes are read from Unreleased. Impact: consumers are not told that TypeConverterRegistry, ITypeConverterRegistry, CompiledRouteBuilder, NestedCompiledRouteBuilder, ExecutionStrategy, SuppressNuruInvokerGenerationAttribute, NuruTestContext, AddReplOptions, the Map(Func<NestedCompiledRouteBuilder<...>>) overloads, PathExtensions and AppContextExtensions are gone, or what replaces them. The existing Unreleased bullet on interface parameter renames also still tells readers about `ITypeConverterRegistry.RegisterConverter` `converter` to `routeTypeConverter`, an interface that no longer exists. Fix: add one BREAKING bullet under `### Removed` that names these types and members and their replacements (AddRepl, AddTypeConverter with IRouteTypeConverter, Map(string), TimeWarp.Amuru for the AppContext members, TestTerminalContext for capturing test output), tagged (685), and drop the ITypeConverterRegistry clause from the rename bullet. Recurrence: a public API diff check in the PR gate that requires a changelog entry when a public type or member disappears (proposed, not existing).

## Reviewer notes

Reviewed origin/master...72619d2d1 against the task, the implementer's restatement, and the RR-core-01, RR-core-02 and RR-core-07 text from the task 643 review.

Correctness: every item in the RR-core-07 inventory is gone, along with the three dead entry points and both extension files. BooleanConverter, the public HelpOptions properties, AddConfiguration and CompiledRoute remain. A repository search found no live source, test, sample or tool code that still names a removed type. A search of the master checkouts of the org repos for the main type names found only TimeWarp.Amuru's own AppContext members, comments that mention the builder names, and Jaribu reading AppContext.GetData directly. The interpreter's builder-type list drops only NestedCompiledRouteBuilder. ConfigureHelp keeps its null check and stops running the lambda; the generator reads the filters through HelpOptionsExtractor, and the removed field had no reader. The new test methods in routing-17 call the builder with patterns the conversion map supports.

Test coverage: I compared each case in the two deleted registry tests with the routing tests. URI, FileInfo and DirectoryInfo are in routing-23. IPv4, IPv6 and invalid IP are in routing-44. Defined and undefined enum values, and flags names and raw numbers, are in routing-29. Double, thousands separator and DateTime under de-DE, and yes/no/invalid booleans, are in routing-30. DateOnly, TimeOnly, nullable DateOnly and invalid dates and times are the new cases in routing-17. The edits to routing-23 and routing-29 rename handler parameters and placeholders and correct one Purpose comment; no assertion was loosened. The suppression baseline only shrinks, because the suppressed code was deleted.

Record: Results and How to validate cover the build, the six targeted routing files and the audit. They do not include a full test run, so CI must supply that. No gate or targeted command was run in this review.

Conclusion: no bug found. Two documentation suggestions are open: reference pages that still teach removed APIs (M1), and a missing changelog entry for the breaking removals (M2).
