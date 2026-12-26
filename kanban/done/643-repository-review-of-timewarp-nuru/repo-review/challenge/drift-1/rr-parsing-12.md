# RR-parsing-12 by grok-4.7 (reviewer-grok)

RR-parsing-12 Revise
Generated dispatch does not parse patterns. The runtime assembly still does, for an app. `timewarp-nuru.csproj:93` compiles all of `timewarp-nuru-parsing` into `TimeWarp.Nuru`. Nothing under `source/timewarp-nuru/` calls `PatternParser`. The frozen MCP exe does: `validate-route-tool.cs:16` and `generate-handler-tool.cs:16` call `PatternParser.Parse` and walk `CompiledRoute` matchers, through `timewarp-nuru-mcp.csproj:44`. Parser tests call `PatternParser` throughout `tests/timewarp-nuru-tests/parser/`. The duplicate compile is real (`timewarp-nuru-analyzers.csproj:58`) and is the CS0433 reason named in `tests/ci-standalone/run-standalone-tests.cs:26` and `tests/ci-tests/Directory.Build.props`.
Corrected claim: Opportunity, with a live caller. The title "no app runs" is false while MCP calls `PatternParser.Parse`. Do not remove the `Compile Include` until that caller and the parser tests move. After that, the `PatternException` JSON registrations can go.


Status: complete
