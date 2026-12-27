# Write each builder method once

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 686

## Checklist

- [ ] **RR-core-08:** The builder types are generic and virtual for subclasses that cannot exist.
- [ ] **RR-gen-model-09:** Each builder method is written three times for one implementation.

## What to do

- Seal `NuruAppBuilder`, and use one endpoint builder. Then use one sealed `IrAppBuilder`, and delete the abstractions folder.

## Findings

### RR-core-08

- **Where:** `builders/endpoint-builder.cs:28-117`; `builders/group-endpoint-builder.cs:21-76`;
`builders/nuru-app-builder/`; `nuru-app-builder-extensions.updates.cs:21-22`
- **Fix:** make `NuruAppBuilder` sealed and non-virtual, delete the non-generic `EndpointBuilder`, and use one
  endpoint builder with the parent type as its parameter for both cases.

### RR-gen-model-09

- **Where:** `ir-builders/ir-app-builder.cs:28`, `:261-296`; `ir-builders/ir-route-builder.cs:127-138`;
`ir-builders/ir-group-builder.cs`; `ir-builders/abstractions/`
- **Fix:** one sealed, non-generic `IrAppBuilder`, with void methods. `IrRouteBuilder` and `IrGroupBuilder` take their parent as a common
  base type that has `Map`, `WithGroupPrefix` and the register action. Delete `ir-builders/abstractions/`. RR-core-08 proposes the same for the
  runtime builder, and the reason to mirror it ends with that.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 1bd08a7dd.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T49 of the repository review in task 643. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.
