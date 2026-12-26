# RR-x-01 by grok-4.7 (reviewer-grok)

RR-x-01 Uphold
The eight cited programs still end in a bare `await app.RunAsync(args);`: the six files under `samples/endpoints/05-pipeline/`, `samples/fluent/01-hello-world/fluent-hello-world-lambda.cs:20`, and `samples/fluent/03-syntax/fluent-syntax-examples.cs:178`. `samples/endpoints/readme.md:36` and `skills/tw-nuru/SKILL.md:391` teach that same statement. The DevCli readme statement is now at `source/timewarp-nuru-devcli/readme.md:462` (the synthesis body still says `:441`). The skill also has `return await` at `:57` and `:374`; those examples do not remove the fluent example at `:391`.

An unknown command is `return 1` in `source/timewarp-nuru-analyzers/generators/emitters/interceptor-emitter.builtin-routes.cs:233-237`. A handler exception is `return 1` in `source/timewarp-nuru/invocation/nuru-app.cli-run.cs:263-268`. Neither assignment writes `Environment.ExitCode`. `NuruCallContext.CurrentExitCode` writes that property only when a caller assigns it and no call context is current (`source/timewarp-nuru/invocation/nuru-call-context.cs:54-62`). Generated `RunAsync` returns the int (`interceptor-emitter.cs:176` and `:185`). `ExecuteRouteAsync` does assign `CurrentExitCode = 0` at `interceptor-emitter.cs:241-242`, which clears a stale code and does not record the later `1`. The exception sample's behavior rethrows (`samples/endpoints/05-pipeline/exception/behaviors/exception-handling-behavior.cs:19-37`), so that throw still takes the `return 1` path.

A top-level `await` of `Task<int>` with no `return` is an `async Task` entry point, so the process code stays `Environment.ExitCode`. On these two paths that value is left at `0`. A handler that assigns `CurrentExitCode` does reach the process code even when the return is discarded; that is a different path from the finding's trigger. `return await app.RunAsync(args);` is already the pattern in the other samples, and setting `Environment.ExitCode` inside core would leak across apps in one process.


Status: complete
