#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj
#:package TimeWarp.Amuru

#region Purpose
// Pins --json-args option defaults, missing required positionals, conversion errors, and stdin/TTY handling (task 478); split from routing-33-json-args.cs.
#endregion

#region Design
// DotNet.Run() has no WithStandardInput yet, so the harness is built once with the typed builder and its
// apphost runs directly with stdin piped in.
// util-linux `script` gives the child a pty. It is in the wslc runner image and on ubuntu-latest; python3 is
// not in the image. The child's stdout and stderr go to files, so only stdin is a TTY, and `-e` returns the
// child's exit code.
#endregion

using TimeWarp.Amuru;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing.JsonArgsStdinAndDefaults
{
[TestTag("Routing")]
public class JsonArgsStdinAndDefaultsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<JsonArgsStdinAndDefaultsTests>();

  public static async Task Should_keep_option_defaults_when_the_json_key_is_absent()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<JsonArgs478ShipCommand>()
      .Build();

    int baseline = await nuruApp.RunAsync(["ship", "--env", "prod"]);
    baseline.ShouldBe(0);
    testTerminal.OutputContains("env:prod|title:untitled|retries:3").ShouldBeTrue();

    testTerminal.Clear();
    int fromJson = await nuruApp.RunAsync(["ship", "--json-args", """{"env":"prod"}"""]);
    fromJson.ShouldBe(0);
    testTerminal.OutputContains("env:prod|title:untitled|retries:3").ShouldBeTrue();
  }

  public static async Task Should_name_a_missing_required_positional_when_later_literals_match()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("promote {env} now")
        .WithHandler((string env) => $"promoted:{env}")
        .AsCommand()
        .Done()
      .Build();

    int missing = await nuruApp.RunAsync(["promote", "now", "--json-args", "{}"]);
    missing.ShouldBe(1);
    testTerminal.ErrorContains("Missing required value 'env'").ShouldBeTrue();
    testTerminal.ErrorContains("Unknown command").ShouldBeFalse();

    testTerminal.Clear();
    int wrongLiteral = await nuruApp.RunAsync(["promote", "later", "--json-args", "{}"]);
    wrongLiteral.ShouldBe(1);
    testTerminal.ErrorContains("Unknown command").ShouldBeTrue();

    testTerminal.Clear();
    int ok = await nuruApp.RunAsync(["promote", "now", "--json-args", """{"env":"prod"}"""]);
    ok.ShouldBe(0);
    testTerminal.OutputContains("promoted:prod").ShouldBeTrue();
  }

  public static async Task Should_keep_option_errors_when_a_literal_follows_a_parameter()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("promote {env} now --verbose,-v --title? {title}")
        .WithHandler((string env, bool verbose, string? title) => $"promoted:{env}|{verbose}|{title}")
        .AsCommand()
        .Done()
      .Build();

    int typo = await nuruApp.RunAsync(["promote", "prod", "now", "--verbos", "--json-args", "{}"]);
    typo.ShouldBe(1);
    testTerminal.ErrorContains("Unknown option '--verbos'. Did you mean '--verbose'?").ShouldBeTrue();

    testTerminal.Clear();
    int missing = await nuruApp.RunAsync(["promote", "prod", "now", "--title", "--json-args", "{}"]);
    missing.ShouldBe(1);
    testTerminal.ErrorContains("Missing value for option 'title'").ShouldBeTrue();
  }

  public static async Task Should_not_call_an_argv_conversion_failure_a_json_type_error()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("deploy --count {count:int}")
        .WithHandler((int count) => $"count:{count}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["deploy", "--count", "nope", "--json-args", "{}"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("wrong JSON type").ShouldBeFalse();
    testTerminal.ErrorContains("Invalid value for 'count'").ShouldBeTrue();
    testTerminal.ErrorContains("Expected int").ShouldBeTrue();
  }

  public static async Task Should_cover_stdin_tty_and_a_builtin_that_does_not_read_stdin()
  {
    string dir = FindTestAppsHarnessDir();
    Directory.CreateDirectory(dir);
    string harness = Path.Combine(dir, "harness.cs");
    try
    {
      await File.WriteAllTextAsync(harness, """
        using TimeWarp.Nuru;
        NuruApp app = NuruApp.CreateBuilder()
          .Map("apply {patch}").WithHandler((string patch) => patch.Length.ToString()).Done()
          .Build();
        return await app.RunAsync(args);
        """);

      string app = await BuildHarness(harness);

      string big = new('x', 131073);
      (int bigCode, string bigOut, string bigErr) = await RunApp(app, ["apply", "--json-args", "-"], "{\"patch\":\"" + big + "\"}");
      bigCode.ShouldBe(0, bigErr + bigOut);
      bigOut.ShouldContain("131073");

      (int emptyCode, _, string emptyErr) = await RunApp(app, ["apply", "--json-args", "-"], "");
      emptyCode.ShouldBe(1, emptyErr);
      emptyErr.ShouldContain("empty stdin");

      (int ttyCode, _, string ttyErr) = await RunOnPty(harness, ["apply", "--json-args", "-"]);
      ttyCode.ShouldBe(1, ttyErr);
      ttyErr.ShouldContain("requires redirected stdin");

      (int versionCode, string versionOut, string versionErr) = await RunApp(app, ["--version", "--json-args", "-"], "");
      versionCode.ShouldBe(0, versionErr + versionOut);
      versionErr.ShouldNotContain("empty stdin");
      versionOut.ShouldNotBeNullOrWhiteSpace();
    }
    finally
    {
      if (File.Exists(harness))
        File.Delete(harness);
      string output = HarnessOutputDir(harness);
      if (Directory.Exists(output))
        Directory.Delete(output, recursive: true);
    }
  }

  private static string FindTestAppsHarnessDir()
  {
    foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
      DirectoryInfo? directoryInfo = new(start);
      while (directoryInfo is not null)
      {
        string candidate = Path.Combine(directoryInfo.FullName, "tests", "test-apps", "Directory.Build.props");
        if (File.Exists(candidate))
          return Path.Combine(directoryInfo.FullName, "tests", "test-apps", "json-args-harness");

        directoryInfo = directoryInfo.Parent;
      }
    }

    throw new InvalidOperationException("tests/test-apps was not found.");
  }

  private static string HarnessOutputDir(string harness) =>
    Path.Combine(Path.GetDirectoryName(harness)!, "bin-478");

  private static async Task<string> BuildHarness(string harness)
  {
    string output = HarnessOutputDir(harness);
    CommandOutput buildCommandOutput = await DotNet.Build(harness)
      .WithOutput(output)
      .WithNoValidation()
      .CaptureAsync();
    buildCommandOutput.ExitCode.ShouldBe(0, buildCommandOutput.Stdout + buildCommandOutput.Stderr);
    return Path.Combine(output, OperatingSystem.IsWindows() ? "harness.exe" : "harness");
  }

  private static async Task<(int ExitCode, string Stdout, string Stderr)> RunApp(
    string app,
    string[] args,
    string stdin)
  {
    CommandOutput commandOutput = await Shell.Builder(app)
      .WithArguments(args)
      .WithStandardInput(stdin)
      .WithNoValidation()
      .CaptureAsync();
    return (commandOutput.ExitCode, commandOutput.Stdout, commandOutput.Stderr);
  }

  private static async Task<(int ExitCode, string Stdout, string Stderr)> RunOnPty(string harness, string[] args)
  {
    string stem = Path.Combine(Path.GetTempPath(), $"nuru-json-args-478-pty-{Guid.NewGuid():N}");
    string stdoutPath = stem + ".out";
    string stderrPath = stem + ".err";
    string[] argv = ["dotnet", "run", harness, "--", .. args];
    string command = string.Join(' ', argv.Select(ShellQuote))
      + " >" + ShellQuote(stdoutPath)
      + " 2>" + ShellQuote(stderrPath);

    try
    {
      CommandOutput commandOutput = await Shell.Builder("script")
        .WithArguments("-q", "-e", "-c", command, "/dev/null")
        .WithStandardInput("")
        .WithNoValidation()
        .CaptureAsync();
      string stdout = File.Exists(stdoutPath) ? await File.ReadAllTextAsync(stdoutPath) : "";
      string stderr = File.Exists(stderrPath) ? await File.ReadAllTextAsync(stderrPath) : "";
      return (commandOutput.ExitCode, stdout, stderr + commandOutput.Stdout + commandOutput.Stderr);
    }
    finally
    {
      File.Delete(stdoutPath);
      File.Delete(stderrPath);
    }
  }

  private static string ShellQuote(string value) =>
    "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
}

[NuruRoute("ship")]
public sealed class JsonArgs478ShipCommand : ICommand<Unit>
{
  [Option("env", Description = "Target environment")]
  public string Env { get; set; } = "dev";

  [Option("title", Description = "Display title")]
  public string Title { get; set; } = "untitled";

  [Option("retries", Description = "Retry count")]
  public int Retries { get; set; } = 3;

  internal sealed class Handler(ITerminal terminal) : IRequestHandler<JsonArgs478ShipCommand, Unit>
  {
    public async ValueTask<Unit> Handle(JsonArgs478ShipCommand command, CancellationToken cancellationToken)
    {
      ArgumentNullException.ThrowIfNull(command);
      cancellationToken.ThrowIfCancellationRequested();
      await terminal.WriteLineAsync($"env:{command.Env}|title:{command.Title}|retries:{command.Retries}").ConfigureAwait(false);
      return default;
    }
  }
}
}
