# RR-surface-04 by grok-4.7 (reviewer-grok)

RR-surface-04 Revise
Option conversion is appended at `route-matcher-emitter.cs:183`, and the word comparisons start at `:185` and `:191-208`. A failed conversion returns 1 (`route-matcher-emitter.option-conversions.cs:58-59`) rather than `goto route_skip`. Routes run in descending `ComputedSpecificity` (`interceptor-emitter.method-body.cs:136`). A literal scores 1000, a required parameter 100, a required option 75, and an optional option 25 (`segment-definition.cs:7-9`, `:39`, `:111-112`). `zoom --ratio {level}` therefore scores 1075 and `scale {replicas:int} --ratio? {ratio:double?}` scores 125, so zoom is attempted first. `level` has no type constraint, so `zoom --ratio fast` matches zoom and returns before scale converts anything. The skipped test (`routing-41-argv-fuzz-property.cs:266-282`) expects that command to fail. Under these scores it would pass, so enabling it does not guard the defect.
The mechanism is real for a route that is attempted earlier. `ship now --ratio {ratio:double}` scores 2075. On `zoom --ratio fast` the ship route still parses `--ratio`, fails the double conversion, and returns 1 before it compares the words `ship` and `now`. No such pair was shown in an org CLI, so the trigger stays constructed.
Corrected claim: Violation, constructed. A route attempted earlier converts a shared option and returns exit 1 before its own words are compared, so it can reject another route's valid command. The cited `scale`/`zoom` pair does not, because zoom is more specific and its value is a string. Fix: move the conversion below the word and count checks. Recurrence needs a case where the typed route is the one attempted first. Enabling the skipped test does not do that.


Status: complete
