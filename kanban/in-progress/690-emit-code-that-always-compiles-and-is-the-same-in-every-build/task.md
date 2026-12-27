# Emit code that always compiles and is the same in every build

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-emit-04:** Generated source differs from one build process to the next.
- [ ] **RR-emit-06:** Constructed: emitted code is patched and named with string replacement, which can produce code that does not compile.
- [ ] **RR-extract-08:** Constructed: an options validator that generated code cannot construct is emitted anyway.
- [ ] **RR-extract-09:** Constructed: copied source text is made safe to move in one place only.

## What to do

- **Confirm first:** extract-08. A validator that is not accessible, or that needs constructor arguments, is emitted with `new`.
- Use the index of the alias in its label, and ban `string.GetHashCode` in the analyzer project. This part is small and can go first.
- Prefix emitted locals, use one name sanitizer, and qualify every piece of copied source.
- Require an options validator to be accessible, with an accessible constructor without parameters.
- **Done when** a table test compiles the emitted code for each case.

## Findings

### RR-emit-04

- **Where:** `emitters/route-matcher-emitter.alias-match.cs:61`
- **Fix:** use the alias's index within the route.

### RR-emit-06

- **Where:** `emitters/route-matcher-emitter.option-conversions.cs:52`;
`emitters/type-conversion-map.cs:36`; `emitters/interceptor-emitter.scopes-and-runtime-di.cs:309-346`;
`emitters/interceptor-emitter.scaffold.cs:115-124`
- **Fix:** for 1, ask the map again as the parameter emitter does. For 2, name the emitted local after the
  lambda parameter and emit each field once. For 3, prefix all emitted locals with `__`. For 4, use one
  sanitizer that handles every non-identifier character.

### RR-extract-08

- **Where:** `extractors/handler-extractor.options.cs:74-115`; `nuru-generator.endpoints.cs:50`, `:149`
- **Fix:** require an accessible type with an accessible constructor without parameters.

### RR-extract-09

- **Where:** `interpreter/dsl-interpreter.app-config.cs:198-298`;
`extractors/service-extractor.chain-and-logging.cs:151`, `:167`;
`extractors/service-extractor.http-clients.cs:148`; `extractors/implements-extractor.cs:122`;
`extractors/endpoint-extractor.default-values.cs:89-107`; `extractors/app-extractor.syntax-helpers.cs:63-87`
- **Fix:** pass every copied node through `LambdaBodyQualifier`, then check whether copying user usings can be
  deleted.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.
- A finding that the review marked as not confirmed needs a check first: RR-extract-08. If it does not hold in the current code, drop that part and say so in `work.md`.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T36 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
