# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 17c13deed98f390f86f0ffe7f58ba14c7dd99bf1..09e4149769be911e68f15475d83394fc26bdf1f0
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/timewarp-nuru/builders/endpoint-builder.cs:99

Violation. A group endpoint now converts implicitly to its GroupBuilder, but the interpreter ignores the conversion and registers later routes under the wrong prefix, with no diagnostic. The deleted GroupEndpointBuilder had no implicit conversion, and its Design region said a group chain must be closed with Done(). Sharing EndpointBuilder<TBuilder> adds the operator for groups.

Trigger: `GroupBuilder<NuruAppBuilder> group = builder.WithGroupPrefix("admin").Map("users").WithHandler(...).AsQuery(); group.Done().Map("status").WithHandler(...).AsQuery().Done(); NuruApp app = builder.Build();`. In C#, group.Done() returns the app builder. In the interpreter the variable still holds the open IrRouteBuilder, so DispatchDone closes the route and returns the group, and `status` is mapped inside `admin`. By the same path, group.WithGroupPrefix(...) should throw NURU_S999 on valid code, because DispatchWithGroupPrefix rejects an IrRouteBuilder (read in the code, not run).

Targeted command, run to check this one suspected bug: `dotnet run probe.cs` with that program, in a temp folder outside the repo. It compiled without a Nuru diagnostic. `status` printed `Unknown command` and exited 1, while `admin status` ran the status handler and exited 0.

No org source uses this form today, because it did not compile before this change. I still rate it a bug and not a constructed trigger: it is ordinary use of an API this change adds, not an unusual machine or repo setup. generator-83 already uses the same assignment form for apps (`NuruAppBuilder parent = builder.Map("fourth")...`), and it exempts op_Implicit from its coverage check, so the test cannot catch this.

Impact: a command is published under the wrong path and the intended path is unknown.

Fix: either delete the implicit operator, since Done() and Builder already return the parent, and update its callers; or complete the open route when an IrRouteBuilder value is stored in a variable whose type is not EndpointBuilder (ProcessVariableDeclaration, EvaluateAssignment and ResolveIdentifier).

Recurrence: add the program above as a generator test. If the operator stays, drop the op_Implicit exemption in generator-83 or cover it for both parents.

### M2 — Severity: suggestion — Status: open

- Location: changelog.md:119

Opportunity (documentation drift). The change breaks public API but the [Unreleased] section has no entry for it. Earlier tasks recorded their breaks there (685, 701).

Trigger (produced): the public types GroupEndpointBuilder<TGroupParent> and the non-generic EndpointBuilder are removed. NuruAppBuilder and EndpointBuilder<TBuilder> are sealed. EnableCompletion, AddCheckUpdatesRoute, AddMcpRoute and AddServeRoute are no longer generic. Map(string) and Build() on an endpoint are now extension methods for app endpoints only. Line 119 in the same unreleased section still tells callers about a parameter rename on GroupEndpointBuilder.WithHandler, a type the release will not contain.

Impact: someone upgrading to 4.0 finds no replacement for the removed types and reads about one that is gone.

Fix: add a BREAKING entry for 703 naming the removed types and their replacement (EndpointBuilder<GroupBuilder<TParent>> for groups, EndpointBuilder<NuruAppBuilder> for apps), the sealed types and the non-generic extensions. Mention that grouped routes gain WithAlias and Implements<T>. Remove GroupEndpointBuilder.WithHandler from line 119.

### M3 — Severity: nit — Status: open

- Location: documentation/user/features/shell-completion.md:613

Opportunity (documentation drift). The API reference still shows `public static TBuilder EnableCompletion<TBuilder>(this TBuilder builder, ...) where TBuilder : NuruAppBuilder`. This change made the method non-generic in source/timewarp-nuru/completion/nuru-app-builder-extensions.cs.

Trigger (produced): reading the published reference. Impact: the documented signature does not exist, and a call with an explicit type argument does not compile.

Fix: show `public static NuruAppBuilder EnableCompletion(this NuruAppBuilder builder, string? appName = null, Action<CompletionSourceRegistry>? configure = null)` and remove the constraint line.

### M4 — Severity: nit — Status: open

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-group-builder.cs:9

Opportunity. Two Design regions describe members that this change moved.

(1) ir-group-builder.cs:9-11 still says Map extracts segments from the pattern. Map now lives in IrRouteSource and receives a PatternParseResult that the interpreter already produced. The new ir-route-source.cs:6 has the same problem: it says 'Parse only the local pattern', but the class parses nothing.

(2) source/timewarp-nuru/builders/endpoint-builder.cs:11-13 and its 'Build()' bullet describe forwarded Map and Build members on the type for any TBuilder. They are now extension methods in nuru-app-builder-extensions.endpoints.cs, and only for EndpointBuilder<NuruAppBuilder>.

Trigger (produced): reading the regions, which this repo treats as intent. Impact: a reader looks for parsing and forwarding in the wrong file, and may expect Build() on a group endpoint.

Fix: move the segment and prefix note to IrRouteSource and say the interpreter passes in the parsed local pattern. In endpoint-builder.cs, say that Map and Build come from the app-only extensions and that group endpoints close with Done().

## Reviewer notes

Reviewed the full diff against master, the final IR builders, the interpreter's expression, statement and modifier dispatch, the runtime builders, the Build interceptor emitter, the build locator, alias emission, the changed coverage test, the docs, and the kitchen record.

The card is met. Both findings are fixed as written, the four forwarding interfaces are gone, and the implementer's restatement matches the task. The extra changes to the completion, updates, MCP and daemon extensions follow from sealing NuruAppBuilder.

Behaviour that holds:
- Every interpreter dispatcher that relied on a returned builder now calls the void method and returns the same builder.
- Prefix accumulation is the same as before for apps, groups and nested groups, and all groups register through the originating app.
- Reusing the interpreter's parse result removes a second parse, and an invalid pattern is still never registered.
- The Build interceptor now takes the call's receiver type, which is needed because the endpoint Build is an extension method. The recorded builder-02 test runs that path.
- Grouped routes gain WithAlias and Implements. Alias matching already replaces the group prefix and literals, so the documented alias behaviour holds for them.
- A scan of the org's master worktrees found no consumer outside this repo that uses the removed types, subclasses NuruAppBuilder, or passes an explicit type argument to the changed extensions.

The one defect in behaviour is M1: the shared endpoint type gives groups an implicit conversion that the interpreter does not model, and a probe showed a route published under the wrong prefix. M2 to M4 are documentation and comment drift caused by the change.

The recorded Results and How to validate cover the change, so there is no finding on the record. No existing assertion was loosened. The coverage test gained an alias assertion and swapped the removed non-generic type for EndpointBuilder<NuruAppBuilder>. Its op_Implicit exemption was there before, but it now also hides M1.
