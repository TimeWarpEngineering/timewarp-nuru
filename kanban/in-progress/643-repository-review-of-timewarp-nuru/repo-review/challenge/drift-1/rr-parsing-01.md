# RR-parsing-01 by grok-4.7 (reviewer-grok)

RR-parsing-01 Revise
The punctuation loss is real and produced. `ConsumeDescription` (`source/timewarp-nuru-parsing/parsing/parser/parser.cs:162-199`) keeps only `Identifier` tokens and joins them with a space. Help prints that string (`route-help-emitter.cs:214` and `:258`). timewarp-flow `runfiles/loc-report.cs:41` and `runfiles/skill-cli-check.cs:41`, and timewarp-state `scripts/build.cs:21`, all go through this path. `.` `'` `(` `)` `/` and `,` are not identifiers, so `Reposet name. Defaults to live.` becomes `Reposet name Defaults to live`, and `(Debug/Release)` becomes `Debug Release`. A word that ends in a dash is one `Invalid` token (`lexer.cs:180-208`) and the whole word is skipped. A hyphen with letters on both sides stays one identifier (`skill-cli-check`).
This is not a break of the parser Design. That region (`parser.cs:12-13`) says unexpected tokens inside a description are skipped, and the code does that. The conflicting rule is `token.cs:8`: description text is everything after a pipe. `RouteTokenType.Description` is never produced.
Corrected claim: Violation of `token.cs:8` and of the help text those three routes write. Not a Violation of `parser.cs`. Fix: copy the raw span from the end of the pipe to the stop token, and replace the parser Design sentence. A parser test with a full stop, an apostrophe, parentheses, and a slash.


Status: complete
