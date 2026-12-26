# RR-x-06 by grok-4.7 (reviewer-grok)

RR-x-06 Revise
These cited lines do split command words again. `route-definition.cs:110` (`CatalogGroupPath`, and only when `GroupPathEquatableArray` is empty), `:197` (`Literals`), and `:218` (`PositionalMatchSegments`) split `GroupPrefix`. So do `json-args-emitter.helpers.cs:192-197` (`GroupWords`), `interceptor-emitter.method-body.cs:348`, `nuru-generator.model.cs:205` (the same prefix strip), `route-help-emitter.cs:145` (`GetLiteralPrefix`), and `route-matcher-emitter.cs:179` and `:193`. `nuru-mcp-tool-catalog.cs:88` splits `Pattern` and keeps tokens that are not parameters or options. `Literals` joins the group prefix and the segment literals and does not include aliases.

Two cited lines do not recompute words. `interceptor-emitter.method-body.cs:136` only orders routes by `ComputedSpecificity`. `route-matcher-emitter.cs:108` emits each alias inside that already ordered route. The alias split is `route-matcher-emitter.alias-match.cs:55`.

The alias-score note holds. Specificity is the sum of segment contributions (`ir-route-builder.cs:51`, `endpoint-extractor.cs:186`), taken before aliases are stored (`endpoint-extractor.cs:188`). A literal contributes `1000` and a required parameter `100` (`segment-definition.cs:39` and `:56-64`). `WithAlias` does not recompute the score. Alias matching then still binds the route's parameters (`alias-match.cs:99-131`). A parent `deploy {env}` scores `1100`, so its alias `ship production` stays `1100` and still requires the parameter. `ship {a} {b}` scores `1200` and is tried first, so `ship production staging` hits that more general route.

Corrected claim: Opportunity. Drop `interceptor-emitter.method-body.cs:136` and `route-matcher-emitter.cs:108` from the recompute list, and cite `route-matcher-emitter.alias-match.cs:55` for the alias split. Keep the other listed splits, with `:110` as the fallback when no group path is stored. One list of word forms on the route, the main form and each alias, each with its own score, is still the single owner. The sibling findings keep the small fixes that do not need that list.

Status: complete
