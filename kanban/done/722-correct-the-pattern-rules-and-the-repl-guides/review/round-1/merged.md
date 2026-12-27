# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: a0e8fc663376f73cd3c89a28f8a369b0efc83f3c..63b2cb82eb95bebe4ac79b5a8448d191bebb2839
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 1 |

## Issues


### M1 — Severity: nit — Status: open

- Axis: general
- Location: documentation/developer/design/resolver/specificity-algorithm.md:73

Opportunity (documentation drift introduced by this change). Design principle 2 now reads "Optional segments: Mark optional segments explicitly in the pattern". That holds for fluent Map patterns only. Trigger (produced): an endpoint class, which this same page uses in its NURU_R004 examples. There, a [Parameter] is optional when its property is nullable (endpoint-extractor.properties.cs:244), and an [Option] is optional unless IsRequired = true (endpoint-extractor.option-attributes.cs:39 and :61). No pattern text marks either one. Line 224 of the page also says an optional parameter is `string?`. Impact: a reader who writes endpoints looks for a pattern marker that does not exist, and cannot tell which segments score 50 or 25 instead of 100 or 75. Fix: state both forms in one sentence, for example: "In a fluent pattern, mark optional segments with `?`. In an endpoint class, a nullable `[Parameter]` property is optional, and an `[Option]` is optional unless `IsRequired = true`." Recurrence: none needed beyond the source links already on the page.

### M2 — Severity: nit — Status: wontfix

- Axis: general
- Location: documentation/developer/design/parser/route-pattern-anatomy.md:127

Opportunity (documentation drift that predates this change). The page says a type constraint "Increases route specificity (typed routes match before untyped)". ParameterDefinition.SpecificityContribution gives 100 points with or without a type, and the corrected specificity-algorithm.md now says so, so the two design pages disagree. Fix: replace the line with "Does not change route specificity". Wontfix here: the task's constraint is "Change only what this card names", and the card does not name this page. It belongs in a separate documentation task.

## Reviewer summary

Round 1 review of task 722, a documentation-only change. The work is accurate apart from one sentence, which needs a small fix pass.

What I checked against the code:
- **Score table:** every weight and worked total matches SegmentDefinition and RouteForm, and dispatch order matches the generator's stable descending sort.
- **Key-binding table:** I parsed key-binding-catalog.assignments.cs with a short throwaway script and compared it with the page. All 62 actions and 261 bindings match (Default 82, Emacs 72, Vi 56, VSCode 51), with no differences.
- **Other pages:** the NURU_P002 and NURU_P006 explanations, the help punctuation text, the history path example and the parsing readme agree with the code.
- **Goal restatement:** it matches the task, so there is no misread to record.

Findings:
- **M1 (nit, open):** the reworded design principle 2 in specificity-algorithm.md says optional segments are marked in the pattern. That is wrong for endpoint classes, where a nullable property or the IsRequired setting decides.
- **M2 (nit, wontfix):** route-pattern-anatomy.md:127 still says typed routes match before untyped ones. That was wrong before this change, and the card does not name that page.

I did not run a build, tests or an audit; the implementer's recorded results cover the change. I added a round 1 review note to work.md and left it unstaged.

Follow-ups outside this card:
- A small task for the route-pattern-anatomy.md line in M2.
- Nothing keeps the generated key table in step with the catalog. The regeneration script exists only in this task's work.md, so a test or dev command would stop the page drifting again.

## Reviewer detail

fix pass needed for open findings M1
