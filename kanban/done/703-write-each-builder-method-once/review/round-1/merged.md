# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 17c13deed98f390f86f0ffe7f58ba14c7dd99bf1..09e4149769be911e68f15475d83394fc26bdf1f0
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/timewarp-nuru/builders/endpoint-builder.cs:99

Violation. A group endpoint now converts implicitly to its GroupBuilder, but the interpreter ignores the conversion and registers later routes under the wrong prefix, with no diagnostic. The deleted GroupEndpointBuilder had no implicit conversion, and its Design region said a group chain must be closed with Done(). Sharing EndpointBuilder<TBuilder> adds the operator for groups.

Trigger: `GroupBuilder<NuruAppBuilder> group = builder.WithGroupPrefix("admin").Map("users").WithHandler(...).AsQuery(); group.Done().Map("status").WithHandler(...).AsQuery().Done(); NuruApp app = builder.Build();`. In C#, group.Done() returns the app builder. In the interpreter the variable still holds the open IrRouteBuilder, so DispatchDone closes the route and returns the group, and `status` is mapped inside `admin`. By the same path, group.WithGroupPrefix(...) should throw NURU_S999 on valid code, because DispatchWithGroupPrefix rejects an IrRouteBuilder (read in the code, not run).

Targeted command, run to check this one suspected bug: `dotnet run probe.cs` with that program, in a temp folder outside the repo. It compiled without a Nuru diagnostic. `status` printed `Unknown command` and exited 1, while `admin status` ran the status handler and exited 0.

No org source uses this form today, because it did not compile before this change. I still rate it a bug and not a constructed trigger: it is ordinary use of an API this change adds, not an unusual machine or repo setup. generator-83 already uses the same assignment form for apps (`NuruAppBuilder parent = builder.Map("fourth")...`), and it exempts op_Implicit from its coverage check, so the test cannot catch this.

Impact: a command is published under the wrong path and the intended path is unknown.

Fix: either delete the implicit operator, since Done() and Builder already return the parent, and update its callers; or complete the open route when an IrRouteBuilder value is stored in a variable whose type is not EndpointBuilder (ProcessVariableDeclaration, EvaluateAssignment and ResolveIdentifier).

Recurrence: add the program above as a generator test. If the operator stays, drop the op_Implicit exemption in generator-83 or cover it for both parents.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: changelog.md:119

Opportunity (documentation drift). The change breaks public API but the [Unreleased] section has no entry for it. Earlier tasks recorded their breaks there (685, 701).

Trigger (produced): the public types GroupEndpointBuilder<TGroupParent> and the non-generic EndpointBuilder are removed. NuruAppBuilder and EndpointBuilder<TBuilder> are sealed. EnableCompletion, AddCheckUpdatesRoute, AddMcpRoute and AddServeRoute are no longer generic. Map(string) and Build() on an endpoint are now extension methods for app endpoints only. Line 119 in the same unreleased section still tells callers about a parameter rename on GroupEndpointBuilder.WithHandler, a type the release will not contain.

Impact: someone upgrading to 4.0 finds no replacement for the removed types and reads about one that is gone.

Fix: add a BREAKING entry for 703 naming the removed types and their replacement (EndpointBuilder<GroupBuilder<TParent>> for groups, EndpointBuilder<NuruAppBuilder> for apps), the sealed types and the non-generic extensions. Mention that grouped routes gain WithAlias and Implements<T>. Remove GroupEndpointBuilder.WithHandler from line 119.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: documentation/user/features/shell-completion.md:613

Opportunity (documentation drift). The API reference still shows `public static TBuilder EnableCompletion<TBuilder>(this TBuilder builder, ...) where TBuilder : NuruAppBuilder`. This change made the method non-generic in source/timewarp-nuru/completion/nuru-app-builder-extensions.cs.

Trigger (produced): reading the published reference. Impact: the documented signature does not exist, and a call with an explicit type argument does not compile.

Fix: show `public static NuruAppBuilder EnableCompletion(this NuruAppBuilder builder, string? appName = null, Action<CompletionSourceRegistry>? configure = null)` and remove the constraint line.

### M4 — Severity: nit — Status: open

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:9

Opportunity. Two Design regions describe members that this change moved.

(1) ir-group-builder.cs:9-11 still says Map extracts segments from the pattern. Map now lives in IrRouteSource and receives a PatternParseResult that the interpreter already produced. The new ir-route-source.cs:6 has the same problem: it says 'Parse only the local pattern', but the class parses nothing.

(2) source/timewarp-nuru/builders/endpoint-builder.cs:11-13 and its 'Build()' bullet describe forwarded Map and Build members on the type for any TBuilder. They are now extension methods in nuru-app-builder-extensions.endpoints.cs, and only for EndpointBuilder<NuruAppBuilder>.

Trigger (produced): reading the regions, which this repo treats as intent. Impact: a reader looks for parsing and forwarding in the wrong file, and may expect Build() on a group endpoint.

Fix: move the segment and prefix note to IrRouteSource and say the interpreter passes in the parsed local pattern. In endpoint-builder.cs, say that Map and Build come from the app-only extensions and that group endpoints close with Done().

## Reviewer summary

Round 1 review of task 703 at 09e414976, one general axis. The refactor does what the card asks. NuruAppBuilder is sealed and non-virtual, and one EndpointBuilder<TBuilder> serves apps and groups. IrAppBuilder is sealed with void configuration methods, IrRouteSource is the shared parent, and the abstractions files are gone. The implementer's restatement matches the task, so there is no misread to record.

Four findings are open: one bug, one suggestion and two nits.
- M1 (bug): the single endpoint builder gives group endpoints an implicit conversion to their GroupBuilder, which they did not have before. The interpreter ignores that conversion, so a following Done() leaves it inside the group and the next route silently gets the group prefix. I confirmed this by running a small program. No org code uses this form today, because it did not compile before this change.
- M2 (suggestion): the breaking public API changes have no changelog entry.
- M3 (nit): shell-completion.md still shows the old generic EnableCompletion signature.
- M4 (nit): two Design regions describe members that moved.

Tests and gates: I did not run the build, tests or audit. The recorded Results list a clean build, three passing test files (4/4, 3/3, 4/4) and a passing audit, and they cover the changed builder paths. I ran one targeted probe for M1 from my own temp folder, then deleted that folder. Product files are unchanged.

Next step: a fix pass on M1 to M4. The changes are small.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
