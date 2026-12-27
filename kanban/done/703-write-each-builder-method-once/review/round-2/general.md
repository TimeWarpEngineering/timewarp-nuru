# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 09e4149769be911e68f15475d83394fc26bdf1f0..f8b0a42b349946c4d29e5922486982f558cae9fa
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/interpreter/dsl-interpreter.expressions.cs:42

Violation. A group endpoint converted implicitly to its GroupBuilder, but the interpreter ignored the conversion and registered later routes under the wrong prefix. Fixed in e92bb75ff: EvaluateExpression asks Roslyn for the conversion on each expression and, when it is EndpointBuilder's op_Implicit, completes the open route through TryDoneRoute and returns the parent. Declarations, assignments, field assignments and returns all evaluate through this method, so the variable now holds the parent. IrRouteBuilder.Done() registers a route at most once, so converting the same endpoint twice does not duplicate it. The new test Implicit_endpoint_conversions_resume_at_the_parent in generator-83 covers the round 1 program, the app conversion, group reassignment and WithGroupPrefix after a conversion. That test now covers the operator for both parents, so the op_Implicit exemption in the coverage check is acceptable.

### M2 — Severity: suggestion — Status: fixed

- Location: changelog.md:83

Opportunity (documentation drift). The breaking public API changes had no changelog entry. Fixed: the [Unreleased] section has a BREAKING entry for 703 naming the replacements for EndpointBuilder and GroupEndpointBuilder<TParent>, the sealed types, the app-only Map(string) and Build() extensions, the non-generic extension methods, and WithAlias and Implements<T> on grouped routes. The parameter rename list now names EndpointBuilder<TBuilder>.WithHandler and no longer mentions GroupEndpointBuilder.

### M3 — Severity: nit — Status: fixed

- Location: documentation/user/features/shell-completion.md:613

Opportunity (documentation drift). The reference showed the old generic EnableCompletion signature. Fixed: it now shows the non-generic NuruAppBuilder signature, which matches source/timewarp-nuru/completion/nuru-app-builder-extensions.cs, and the constraint line is gone.

### M4 — Severity: nit — Status: fixed

- Location: source/timewarp-nuru-analyzers/generators/ir-builders/ir-route-source.cs:6

Opportunity. Two Design regions described members that had moved. Fixed: ir-group-builder.cs drops the Map notes, ir-route-source.cs says the interpreter passes in the parsed local pattern and reports invalid ones, and endpoint-builder.cs says Map and Build are extensions for app endpoints only and that grouped chains close with Done().

## Reviewer notes

Reviewed the delta since round 1 (09e414976..f8b0a42b3), whose product changes are all in e92bb75ff, and rechecked M1 to M4 against the current code.

Interpreter fix: I read EvaluateExpression, its callers (local declarations, assignments, field lookup, returns and expression statements), TryDoneRoute, and the route, group and route-source IR builders. The conversion check runs before the value is stored, applies to both app and group parents, reuses the existing completion path with its diagnostic handling, and cannot register a route twice. It sits in one place, so no caller needs its own handling. Parenthesized expressions work because the conversion belongs to the outer expression.

Test: the new generator-83 case asserts the exact ordered full patterns, including the root `status` route that round 1 showed under the wrong prefix. No assertion was loosened.

Documentation and design notes: the changelog, completion reference and Design regions match the source. No tracked source, test or documentation file still refers to the deleted IR interfaces, and outside the kanban folder GroupEndpointBuilder appears only in the changelog's migration entry.

Plan alignment: the implementer's restatement matches the task, and the added fix-pass line only records the round 1 findings. The recorded gates cover the fix: a clean build, generator-83 at 5/5 and an audit with no failures. The builder-02 and routing-27 files were not rerun after the fix, which leaves CI as the first full run on this commit. I ran no gates and no targeted command.

Conclusion: all four findings are fixed, with no new findings.
