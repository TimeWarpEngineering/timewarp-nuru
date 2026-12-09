#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools

#region Purpose
// Legacy entry point for the MCP tests that delegates to the official CI runner, tests/ci-tests/run-ci-
// tests.cs.
#endregion

#region Design
// The runner itself is a legacy entry point that delegates to the official CI runner.
// Prefer: dotnet run tests/ci-tests/run-ci-tests.cs
// MCP tests (mcp-01..08, excluding mcp-02) live in the multi-mode assembly.
#endregion

using TimeWarp.Amuru;
using TimeWarp.Terminal;

string scriptsDir = AppContext.GetData("EntryPointFileDirectoryPath") as string
  ?? Environment.CurrentDirectory;
string testsRoot = Path.GetFullPath(Path.Combine(scriptsDir, ".."));
string repoRoot = Path.GetFullPath(Path.Combine(testsRoot, ".."));
string ciTestRunner = Path.Combine(testsRoot, "ci-tests", "run-ci-tests.cs");

await Terminal.WriteLineAsync("Delegating to tests/ci-tests/run-ci-tests.cs (official CI runner)...");
await Terminal.WriteLineAsync();

return await DotNet.Run()
  .WithFile(ciTestRunner)
  .WithArguments([.. args])
  .WithWorkingDirectory(repoRoot)
  .WithNoValidation()
  .RunAsync();
