#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru-daemon/timewarp-nuru-daemon.csproj
#:project $(SourceDirectory)timewarp-nuru-mcphost/timewarp-nuru-mcphost.csproj

#region Purpose
// Pins the served-app sample as real processes (task 508-005): --daemon starts a detached server, later
// calls forward to it, local-only routes and --no-daemon run in the CLI process, `served-app mcp` forwards
// tools/call, and serve --status and --stop manage the server.
#endregion

#region Design
// The sample is built once; later calls run the built app. With no server the call runs in the CLI process;
// --daemon starts the server and forwards; later calls forward to the same server without --daemon.
// Local-only routes and --no-daemon run in the CLI process. The caller's directory travels with the call, and stderr
// and the exit code come back from the server.
// --json-args - is read by the CLI, then forwarded as the object. The MCP host forwards tools/call to the same server.
// DotNet.Run() has no WithStandardInput or WithTimeout yet, so the sample is built once with the typed builder and its
// apphost runs directly.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Daemon.ServedApp
{
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using TimeWarp.Amuru;
using TimeWarp.Nuru.Daemon;

[TestTag("Daemon")]
public class DaemonServedAppTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DaemonServedAppTests>();

  public static async Task Should_forward_cli_and_mcp_calls_to_one_server()
  {
    string socketDirectory = Directory.CreateTempSubdirectory("nuru-sa-sock-").FullName;
    string socket = Path.Combine(socketDirectory, "sa.sock");
    string workDirectory = Directory.CreateTempSubdirectory("nuru-sa-").FullName;

    CommandOutput versionCommandOutput = await RunAsync(socket, build: true, args: ["--version"]);
    versionCommandOutput.ExitCode.ShouldBe(0, versionCommandOutput.Stdout + versionCommandOutput.Stderr);

    try
    {
      (await RunAsync(socket, args: ["serve", "--status"])).ExitCode.ShouldBe(1);

      string occupied = Directory.CreateDirectory(Path.Combine(socketDirectory, "occupied.sock")).FullName;
      CommandOutput launchCommandOutput = await RunAsync(occupied, args: ["--daemon", "pid"]);
      launchCommandOutput.ExitCode.ShouldBe(1);
      launchCommandOutput.Stderr.ShouldContain("exited with code");
      launchCommandOutput.Stderr.ShouldContain("another process took");

      int localPid = ParsePid(await RunAsync(socket, args: ["pid"]));

      int serverPid = ParsePid(await RunAsync(socket, args: ["--daemon", "pid"]));
      serverPid.ShouldNotBe(localPid);

      CommandOutput statusCommandOutput = await RunAsync(socket, args: ["serve", "--status"]);
      statusCommandOutput.ExitCode.ShouldBe(0, statusCommandOutput.Stderr);
      statusCommandOutput.Stdout.ShouldContain($"pid {serverPid.ToString(CultureInfo.InvariantCulture)}");

      ParsePid(await RunAsync(socket, args: ["pid"])).ShouldBe(serverPid);
      CommandOutput countCommandOutput = await RunAsync(socket, args: ["count", "hello"]);
      countCommandOutput.Stdout.Trim().ShouldBe("5");

      ParsePid(await RunAsync(socket, args: ["local-pid"])).ShouldNotBe(serverPid);
      (await RunAsync(socket, args: ["local-echo", "hi"])).Stdout.ShouldNotContain($"pid {serverPid.ToString(CultureInfo.InvariantCulture)}");
      ParsePid(await RunAsync(socket, args: ["--no-daemon", "pid"])).ShouldNotBe(serverPid);

      CommandOutput cwdCommandOutput = await RunAsync(socket, workingDirectory: workDirectory, args: ["cwd"]);
      Path.GetFullPath(cwdCommandOutput.Stdout.Trim()).ShouldBe(Path.GetFullPath(workDirectory));

      CommandOutput failCommandOutput = await RunAsync(socket, args: ["fail", "3"]);
      failCommandOutput.ExitCode.ShouldBe(3);
      failCommandOutput.Stderr.ShouldContain("failing with 3");

      CommandOutput jsonCommandOutput = await RunAsync(socket, stdin: """{"word":"abcdefg"}""", args: ["count", "--json-args", "-"]);
      jsonCommandOutput.ExitCode.ShouldBe(0, jsonCommandOutput.Stderr);
      jsonCommandOutput.Stdout.Trim().ShouldBe("7");

      await using (McpClient mcpClient = await StartMcpAsync(socket))
      {
        CallToolResult pidCallToolResult = await mcpClient.CallToolAsync(Call("pid", "{}"));
        pidCallToolResult.IsError.ShouldBe(false);
        Text(pidCallToolResult).ShouldBe(serverPid.ToString(CultureInfo.InvariantCulture));

        CallToolResult localOnlyCallToolResult = await mcpClient.CallToolAsync(Call("local-pid", "{}"));
        Text(localOnlyCallToolResult).ShouldNotBe(serverPid.ToString(CultureInfo.InvariantCulture));

        CallToolResult wrongTypeCallToolResult = await mcpClient.CallToolAsync(Call("count", """{"word":7}"""));
        wrongTypeCallToolResult.IsError.ShouldBe(true);
        Text(wrongTypeCallToolResult).ShouldContain("wrong JSON type");
      }

      CommandOutput stopCommandOutput = await RunAsync(socket, args: ["serve", "--stop"]);
      stopCommandOutput.Stdout.ShouldContain("server stopped");
      (await RunAsync(socket, args: ["serve", "--status"])).ExitCode.ShouldBe(1);
      File.Exists(socket).ShouldBeFalse();
    }
    finally
    {
      await RunAsync(socket, args: ["serve", "--stop"]);
      Directory.Delete(workDirectory, recursive: true);
      Directory.Delete(socketDirectory, recursive: true);
      Directory.Delete(AppDirectory, recursive: true);
    }
  }

  private static int ParsePid(CommandOutput commandOutput)
  {
    commandOutput.ExitCode.ShouldBe(0, commandOutput.Stderr);
    return int.Parse(commandOutput.Stdout.Trim(), CultureInfo.InvariantCulture);
  }

  private static readonly string AppDirectory = Directory.CreateTempSubdirectory("nuru-sa-app-").FullName;

  private static string AppPath => Path.Combine(AppDirectory, OperatingSystem.IsWindows() ? "served-app.exe" : "served-app");

  private static async Task<CommandOutput> RunAsync(string socket, string[] args, bool build = false, string? workingDirectory = null, string? stdin = null)
  {
    if (build)
    {
      CommandOutput builtCommandOutput = await DotNet.Build(SamplePath())
        .WithOutput(AppDirectory)
        .WithNoValidation()
        .CaptureAsync();
      if (builtCommandOutput.ExitCode != 0)
        return builtCommandOutput;
    }

    ShellBuilder shellBuilder = Shell.Builder(AppPath)
      .WithArguments(args)
      .WithEnvironmentVariable(NuruDaemonOptions.SocketPathEnvironmentVariable, socket)
      .WithTimeout(TimeSpan.FromMinutes(3))
      .WithNoValidation();
    if (workingDirectory is not null)
      shellBuilder = shellBuilder.WithWorkingDirectory(workingDirectory);
    if (stdin is not null)
      shellBuilder = shellBuilder.WithStandardInput(stdin);
    return await shellBuilder.CaptureAsync();
  }

  private static async Task<McpClient> StartMcpAsync(string socket)
  {
    StdioClientTransport stdioClientTransport = new(new StdioClientTransportOptions
    {
      Name = "served-app",
      Command = AppPath,
      Arguments = ["mcp"],
      EnvironmentVariables = new Dictionary<string, string?> { [NuruDaemonOptions.SocketPathEnvironmentVariable] = socket },
      ShutdownTimeout = TimeSpan.FromSeconds(10)
    });
    using CancellationTokenSource timeoutCancellationTokenSource = new(TimeSpan.FromMinutes(2));
    return await McpClient.CreateAsync(stdioClientTransport, cancellationToken: timeoutCancellationTokenSource.Token);
  }

  private static CallToolRequestParams Call(string name, string argumentsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(argumentsJson);
    return new CallToolRequestParams
    {
      Name = name,
      Arguments = jsonDocument.RootElement.EnumerateObject().ToDictionary(jsonProperty => jsonProperty.Name, jsonProperty => jsonProperty.Value.Clone())
    };
  }

  private static string Text(CallToolResult callToolResult) =>
    string.Join("\n", callToolResult.Content.OfType<TextContentBlock>().Select(textContentBlock => textContentBlock.Text));

  private static string SamplePath([CallerFilePath] string thisFile = "") =>
    Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "samples", "endpoints", "16-daemon", "served-app.cs"));
}
}
