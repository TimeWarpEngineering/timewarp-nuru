# Read registrations correctly across files, namespaces and assemblies

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-extract-01:** Constructed: a partial class can stop the generator, because nodes from another file are asked of the wrong semantic model.
- [ ] **RR-extract-02:** Constructed: an in-project AddX method cannot be lowered when its service type is in a namespace.
- [ ] **RR-extract-03:** Constructed: registering an instance is read as registering a type.
- [ ] **RR-extract-10:** Constructed: the decompiler uses a method number from one assembly to read another.

## What to do

- Use one helper that returns the semantic model of a node's own file.
- Pass service types as symbols, not names. Add an "instance" kind of registration, reported like a factory.
- Match a method in the `lib/` assembly by type, name and parameters, not by its number in the reference assembly.

## Findings

### RR-extract-01

- **Where:** `extractors/app-extractor.cs:262-300`; `interpreter/dsl-interpreter.expressions.cs:118-150`
- **Fix:** one helper that returns the model for a node's tree, used by both loops. The correct code already
  exists three times: `interpreter/dsl-interpreter.converters.cs:71-73`,
  `extractors/lambda-body-qualifier.cs:46-52` and `extractors/service-extractor.cs:118-120`.

### RR-extract-02

- **Where:** `extractors/extension-method-lowerer.registration.cs:67-147`, `:175-235`
- **Fix:** return the service type as a symbol from `ServiceExtractor.GetServiceTypesWithSymbol`, as the
  implementation type already is. Then delete `ResolveType`, `ToMetadataName`, `NormalizeMetadataName` and
  `FindTypeByMetadataOrName`, about 100 lines.

### RR-extract-03

- **Where:** `extractors/service-extractor.cs:213-247`, `:270-288`
- **Fix:** treat any argument that is not a `typeof` as a registration that source-generated DI cannot
  build, and report it as factories are reported. `extractors/extension-method-lowerer.helpers.cs:16-45`
  already rejects these arguments, so use one rule for both.

### RR-extract-10

- **Where:** `extractors/referenced-method-decompiler.cs:32-56`, `:91-92`, `:105-167`, `:186-196`
- **Fix:** find the method in the `lib/` assembly by type, name and parameter types, or refuse to lower
  through a reference assembly.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T35 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
