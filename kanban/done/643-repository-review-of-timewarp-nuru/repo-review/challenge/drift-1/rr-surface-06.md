# RR-surface-06 by grok-4.7 (reviewer-grok)

RR-surface-06 Uphold
`ValidateRoutePattern` (`endpoint-extractor.attributes.cs:55-68`) reports NURU_A001 unless the pattern is one literal. These four are not: `telemetry.md:214` `[NuruRoute("greet {name}")]`, `best-practices.md:336` `[NuruRoute("deploy {env}", ...)]`, `samples/endpoints/readme.md:15` `[NuruRoute("greet {name}", ...)]`, and `samples/endpoints/15-httpclient/readme.md:73` `[NuruRoute("weather {city}", ...)]`. The fifth is the two non-static local functions in `aot-compilation.md:180` and `:186`, which is RR-surface-02. `nuru-consumer-check.sh:675-695` reads only `readme.md` and `documentation/user`, and builds a block only when it contains `CreateBuilder` or the old `builder.Map(pattern, handler)` form. The sample readmes, the developer guide, and the skills are outside that list. The telemetry and best-practices attributes sit in fences that do not contain `CreateBuilder`, so those two are skipped even though their files are under `documentation/user`. The counts 47 of 133 were not measured again. The two attribute lines moved (telemetry was 211, best-practices was 335). The five examples and the blind spot are unchanged.


Status: complete
