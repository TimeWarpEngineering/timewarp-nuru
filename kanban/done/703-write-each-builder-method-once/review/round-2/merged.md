# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 09e4149769be911e68f15475d83394fc26bdf1f0..f8b0a42b349946c4d29e5922486982f558cae9fa
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:42

Violation. A group endpoint converted implicitly to its GroupBuilder, but the interpreter ignored the conversion and registered later routes under the wrong prefix. Fixed in e92bb75ff: EvaluateExpression asks Roslyn for the conversion on each expression and, when it is EndpointBuilder's op_Implicit, completes the open route through TryDoneRoute and returns the parent. Declarations, assignments, field assignments and returns all evaluate through this method, so the variable now holds the parent. IrRouteBuilder.Done() registers a route at most once, so converting the same endpoint twice does not duplicate it. The new test Implicit_endpoint_conversions_resume_at_the_parent in generator-83 covers the round 1 program, the app conversion, group reassignment and WithGroupPrefix after a conversion. That test now covers the operator for both parents, so the op_Implicit exemption in the coverage check is acceptable.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: changelog.md:83

Opportunity (documentation drift). The breaking public API changes had no changelog entry. Fixed: the [Unreleased] section has a BREAKING entry for 703 naming the replacements for EndpointBuilder and GroupEndpointBuilder<TParent>, the sealed types, the app-only Map(string) and Build() extensions, the non-generic extension methods, and WithAlias and Implements<T> on grouped routes. The parameter rename list now names EndpointBuilder<TBuilder>.WithHandler and no longer mentions GroupEndpointBuilder.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: documentation/user/features/shell-completion.md:613

Opportunity (documentation drift). The reference showed the old generic EnableCompletion signature. Fixed: it now shows the non-generic NuruAppBuilder signature, which matches source/timewarp-nuru/completion/nuru-app-builder-extensions.cs, and the constraint line is gone.

### M4 — Severity: nit — Status: fixed

- Axis: general
- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-route-source.cs:6

Opportunity. Two Design regions described members that had moved. Fixed: ir-group-builder.cs drops the Map notes, ir-route-source.cs says the interpreter passes in the parsed local pattern and reports invalid ones, and endpoint-builder.cs says Map and Build are extensions for app endpoints only and that grouped chains close with Done().

## Reviewer summary

Round 2 review of task 703 at f8b0a42b3, one general axis, covering the fix commit e92bb75ff. All four round 1 findings are fixed and I found no new ones, so the review is clean.

- M1 (bug): when C# implicitly converts an endpoint to its app or group builder, the interpreter now closes the route and continues from that parent. A new test covers both the app and the group case, including reassigning a group variable, and checks the full route patterns.
- M2: the changelog has a BREAKING entry for the removed, sealed and non-generic builder APIs, and the stale GroupEndpointBuilder reference is gone.
- M3: shell-completion.md shows the current EnableCompletion signature.
- M4: the design notes now describe where the members live.

The implementer's goal matches the task, so there is no misread to record.

Tests and gates: I ran no build, tests or audit, and no targeted probe this round. I checked the fixes by reading the code. The recorded Results list a clean build, generator-83 passing 5/5 and an audit with 0 failures and 2 warnings for the fix pass. After the interpreter fix only generator-83 was rerun locally; the builder and routing test files passed before it, so CI is the first full run on the final code.

I added the review disposition to Results in work.md and left it unstaged for the host. No product files were changed.
