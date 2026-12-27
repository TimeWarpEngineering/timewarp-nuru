# Read every builder call, or report it

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 685

## Checklist

- [ ] **RR-extract-04:** Constructed: most DSL names are dispatched without the semantic check the Design region requires.
- [ ] **RR-extract-05:** Constructed: configuration the generator cannot read is dropped without a diagnostic.
- [ ] **RR-gen-model-02:** Constructed: `ConfigureServices((services, configuration) => ...)` does not compile when it uses the configuration.

## What to do

- Check once, before the switch, that a call is a Nuru builder call.
- Read values with `GetConstantValue`, and report a diagnostic when there is no constant.
- Delete the `ConfigureServices` overload with two parameters, which no org app uses, or carry both names.
- **Done when** a reflection test proves that every public builder member is interpreted or reported.

## Findings

### RR-extract-04

- **Where:** `interpreter/dsl-interpreter.expressions.cs:5-7`, `:152-235`
- **Fix:** call `IsDslBuilderMethod` once before the switch, and delete the per-method calls.

### RR-extract-05

- **Where:** `interpreter/dsl-interpreter.arguments.cs:58-64`;
`interpreter/dsl-interpreter.route-dispatch.cs:28-45`, `:274-316`;
`ir-builders/ir-app-builder.services.cs:86-90`; `extractors/help-options-extractor.cs:197`, `:252`;
`extractors/repl-options-extractor.cs:166`; `extractors/service-extractor.http-clients.cs:6`
- **Fix:** read constants with `SemanticModel.GetConstantValue`, as `ExtractConstantArgument` and
  `extractors/telemetry-options-extractor.cs:125` already do. Report a diagnostic when no constant exists;
  telemetry options already do so with NURU_T001 and NURU_T002. Keep a list of `ConfigureServices` bodies.

### RR-gen-model-02

- **Where:** `models/app-model.cs:55`; `ir-builders/ir-app-builder.services.cs:86-90`;
`interpreter/dsl-interpreter.app-config.cs:198-298`; `emitters/interceptor-emitter.scopes-and-runtime-di.cs:180-190`;
the overload is `source/timewarp-nuru/builders/nuru-app-builder/nuru-app-builder.configuration.cs:54`
- **Fix:** either carry both parameter names in the model, as `LoggingConfiguration` carries `LambdaParameterName`, and pass the
  configuration to the emitted method, or delete the overload. No org app uses it, so deletion is the smaller step.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T33 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
