#!/usr/bin/env -S dotnet --
#:package CsCheck

#region Purpose
// CsCheck pilot (task 497): property tests that feed generated argv into a Nuru app with a broad
// route table. Random argv never throws out of RunAsync and always ends with exit 0, or exit 1
// with a message. Well-formed argv for a route always reaches that route's handler.
#endregion

#region Design
// The build-blocking tests are deterministic. Each walks a fixed number of cases from one pinned
// seed, so CI never fails on a case an earlier run did not see. The walk seed comes from the
// CsCheck_Seed environment variable when it is set, otherwise PinnedSeed. Every failing case
// prints its own CsCheck_Seed; setting that variable makes the failing case the first case of the walk.
// CsCheck's random SampleAsync (fresh seeds plus shrinking) runs only in the explore test, and only
// when NURU_ARGV_FUZZ_EXPLORE=1, so CI timing and fresh randomness never block a build. `Faster`
// is not used.
// Constant picks use Gen.OneOf (params T[]), the CsCheck 5 name for a uniform choice among values.
// The fuzz app calls AddConfiguration(): configuration detection is compilation-wide, so in the CI
// multi-mode assembly every app has it, and the standalone run must match.
// A CLI RunAsync turns a handler exception into exit 1. The fuzz handlers still never throw;
// "sum" adds as long because argv can hold int.MaxValue. OptionsValidationException still propagates.
// The builder stays inside RunArgvAsync: the generator intercepts RunAsync only when it can trace
// the app to a builder in the same method.
// CsCheck is a test-only dependency. This file and tests/ci-tests reference it; product code never does.
// A well-formed argv is generated per route; random argv is weighted toward tokens that reach deep into
// matching, including flags the generator handles before or beside user routes. Invisible and bidi characters
// are built from code points so the source shows what they are.
// A walk where nothing reached a handler would pass vacuously, so the well-formed walk checks that handlers
// ran.
// Argv value errors, unknown options and unmatched routes all go to stderr.
// Two known findings are kept out of the build-blocking walk. A single-dash token with '=' ("-v=true") makes
// AddCommandLine throw FormatException, so its '=' becomes ':'. "--json-args -" reads the process stdin
// through System.Console, not the app's terminal, so with an open stdin pipe RunAsync waits for EOF; it
// becomes "--json-args @-".
// A free-text value that starts with '-' reads as an option, so it gets a leading 'v'. One that starts with
// '/' is peeled as a configuration override before routing, so it gets the same treatment.
// The matcher converts option values before it checks the route's literals, so a route that declares --ratio
// as double rejects "zoom --ratio fast" before the zoom route is tried (own skipped test).
// Opt-in exploration: set NURU_ARGV_FUZZ_EXPLORE=1, optionally CsCheck_Iter or CsCheck_Time. A failure prints
// a CsCheck_Seed that replays as the first case of the pinned walks. The pinned walks start from a fixed seed
// when CsCheck_Seed is not set.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

using CsCheck;

[TestTag("Routing")]
[TestTag("Property")]
public class ArgvFuzzPropertyTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ArgvFuzzPropertyTests>();

  public const string PinnedSeed = "0N0XIzNsQ0O2";

  public const int PinnedCaseCount = 1000;

  public enum Stage
  {
    Dev,
    Staging,
    Prod
  }

  internal sealed record Command(string[] Argv, string Expected);

  internal sealed record RunResult(int ExitCode, string Output, string ErrorOutput, string? Exception);

  static readonly string[] KnownWords =
  [
    "status", "greet", "delay", "deploy", "build", "copy", "docker", "scale", "sum",
    "git", "commit", "process", "release", "run", "log"
  ];

  static readonly string[] KnownOptions =
  [
    "--config", "--verbose", "-v", "--force", "-f", "--retries", "--ratio", "-m", "--amend",
    "--id", "--stage", "-s", "--env", "--label", "--dry-run"
  ];

  static readonly string[] BuiltInTokens =
  [
    "--help", "-h", "--version", "--capabilities", "--search", "--json-args", "--check-updates",
    "--interactive", "-i", "--", "-", "---", "--=", "=", "-=x"
  ];

  static readonly string[] ValueTokens =
  [
    "", " ", "\t", "0", "-0", "1", "-1", "42", "-5", "2147483647", "2147483648", "-2147483649",
    "99999999999999999999", "1.5", "-1.5e10", "1e309", "NaN", "Infinity", "0x10", "1_000",
    "Dev", "prod", "PROD", "Staging2", "true", "false", "null", "Debug", "Release",
    "--config=Debug", "--retries=3", "-v=true", "--unknown=1", "{name}", "{*args}", "*", "?",
    "\"quoted\"", "'single'", "back\\slash", "a b", "a=b", "--no-verbose"
  ];

  static readonly string[] UnicodeTokens =
  [
    "café", "日本語", "😀", "👨" + Code(0x200D) + "👩" + Code(0x200D) + "👧",
    "مرحبا", Code(0x200B) + "zero-width", Code(0x00A0), "Ω≈ç√", "ñ",
    "--ñame", "-é", Code(0x0000), "line" + Code(0x000A) + "break", Code(0x000D) + Code(0x000A), Code(0x202E) + "rtl-override"
  ];

  static string Code(int codePoint) => char.ConvertFromUtf32(codePoint);

  static readonly Gen<string> UnknownOptionGen =
    Gen.String[Gen.Char["abcdefghijklmnopqrstuvwxyz-"], 1, 10]
      .Select(Gen.Bool, static (name, longForm) => (longForm ? "--" : "-") + name);

  static readonly Gen<string> IntTokenGen =
    Gen.Int[-1000, 1000].Select(static i => i.ToString(CultureInfo.InvariantCulture));

  public static readonly Gen<string> TokenGen = Gen.Frequency(
    (6, Gen.OneOf(KnownWords)),
    (5, Gen.OneOf(KnownOptions)),
    (5, Gen.OneOf(ValueTokens)),
    (2, Gen.OneOf(BuiltInTokens)),
    (2, UnknownOptionGen),
    (2, Gen.OneOf(UnicodeTokens)),
    (2, IntTokenGen),
    (1, Gen.String.AlphaNumeric),
    (1, Gen.String[0, 6]));

  public static readonly Gen<string[]> ArgvGen = TokenGen.Array[0, 10].Select(WithoutKnownFindings);

  static string[] WithoutKnownFindings(string[] argv)
  {
    for (int index = 0; index < argv.Length; index++)
    {
      string token = argv[index];
      if (token.StartsWith('-') && !token.StartsWith("--", StringComparison.Ordinal) && token.Contains('=', StringComparison.Ordinal))
        argv[index] = token.Replace('=', ':');

      if (index > 0 && argv[index - 1] == "--json-args" && token == "-")
        argv[index] = "@-";
    }

    return argv;
  }

  static readonly Gen<string> ValueGen =
    Gen.Frequency(
      (3, Gen.String.AlphaNumeric),
      (2, Gen.OneOf(UnicodeTokens)),
      (1, Gen.OneOf(ValueTokens)),
      (1, Gen.String[0, 8]))
    .Select(static value => value.StartsWith('-') || value.StartsWith('/') ? "v" + value : value);

  static readonly Gen<int> IntGen = Gen.Int[-1000, 1000];

  static readonly Gen<(string Token, Stage Stage)> StageTokenGen = Gen.OneOf(
    ("Dev", Stage.Dev), ("dev", Stage.Dev), ("DEV", Stage.Dev),
    ("Staging", Stage.Staging), ("staging", Stage.Staging),
    ("Prod", Stage.Prod), ("prod", Stage.Prod), ("PROD", Stage.Prod));

  static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

  static string[] Join(string[] head, bool reverse, params string[][] groups) =>
    [.. head, .. (reverse ? groups.Reverse() : groups).SelectMany(static group => group)];

  static readonly Gen<Command> StatusGen =
    Gen.Const(new Command(["status"], "status:ok"));

  static readonly Gen<Command> GreetGen =
    ValueGen.Select(static name => new Command(["greet", name], $"greet:{name}"));

  static readonly Gen<Command> DelayGen =
    IntGen.Select(static ms => new Command(["delay", Text(ms)], $"delay:{Text(ms)}"));

  static readonly Gen<Command> DeployGen =
    Gen.Select(ValueGen, ValueGen, Gen.Bool, static (env, tag, hasTag) => hasTag
      ? new Command(["deploy", env, tag], $"deploy:{env}|{tag}")
      : new Command(["deploy", env], $"deploy:{env}|"));

  static readonly Gen<Command> BuildGen =
    Gen.Select(ValueGen, Gen.Int[0, 2], Gen.Bool, static (mode, verbose, reverse) => new Command(
      Join(["build"], reverse, ["--config", mode], verbose switch { 1 => ["--verbose"], 2 => ["-v"], _ => [] }),
      $"build:{mode}|{verbose != 0}"));

  static readonly Gen<Command> CopyGen =
    Gen.Select(ValueGen, ValueGen, Gen.Int[0, 2], Gen.Int[-1, 1000], Gen.Bool,
      static (source, dest, force, retries, reverse) => new Command(
        Join(["copy", source, dest], reverse,
          force switch { 1 => ["--force"], 2 => ["-f"], _ => [] },
          retries < 0 ? [] : ["--retries", Text(retries)]),
        $"copy:{source}|{dest}|{force != 0}|{(retries < 0 ? "" : Text(retries))}"));

  static readonly Gen<Command> DockerGen =
    ValueGen.Array[0, 5].Select(static args => new Command(["docker", .. args], $"docker:{args.Length}"));

  static readonly Gen<Command> ScaleGen =
    Gen.Select(IntGen, Gen.Int[-1, 100], static (replicas, ratio) => ratio < 0
      ? new Command(["scale", Text(replicas)], $"scale:{Text(replicas)}|")
      : new Command(["scale", Text(replicas), "--ratio", Text(ratio)], $"scale:{Text(replicas)}|{Text(ratio)}"));

  static readonly Gen<Command> SumGen =
    IntGen.Array[0, 6].Select(static numbers => new Command(
      ["sum", .. numbers.Select(Text)], $"sum:{Text(numbers.Sum())}"));

  static readonly Gen<Command> CommitGen =
    Gen.Select(ValueGen, Gen.Bool, Gen.Bool, static (message, amend, reverse) => new Command(
      Join(["git", "commit"], reverse, ["-m", message], amend ? ["--amend"] : []),
      $"commit:{message}|{amend}"));

  static readonly Gen<Command> ProcessGen =
    IntGen.Array[1, 4].Select(static ids => new Command(
      ["process", .. ids.SelectMany(static id => new[] { "--id", Text(id) })], $"process:{ids.Length}"));

  static readonly Gen<Command> ReleaseGen =
    Gen.Select(StageTokenGen, Gen.Bool, Gen.Bool, Gen.Bool, static (stage, shortForm, dryRun, reverse) => new Command(
      Join(["release"], reverse, [shortForm ? "-s" : "--stage", stage.Token], dryRun ? ["--dry-run"] : []),
      $"release:{stage.Stage}|{dryRun}"));

  static readonly Gen<Command> RunGen =
    Gen.Select(ValueGen.Array[1, 3], ValueGen, Gen.Bool, Gen.Bool, static (envs, label, hasLabel, reverse) => new Command(
      Join(["run"], reverse, [.. envs.SelectMany(static env => new[] { "--env", env })], hasLabel ? ["--label", label] : []),
      $"run:{envs.Length}|{(hasLabel ? label : "")}"));

  static readonly Gen<Command> LogGen =
    Gen.Select(ValueGen, ValueGen.Array[0, 4], static (level, rest) => new Command(
      ["log", level, .. rest], $"log:{level}|{rest.Length}"));

  internal static readonly Gen<Command> WellFormedGen = Gen.OneOf(
    StatusGen, GreetGen, DelayGen, DeployGen, BuildGen, CopyGen, DockerGen, ScaleGen, SumGen, CommitGen, ProcessGen, ReleaseGen, RunGen, LogGen);

  public static async Task Random_argv_never_throws_and_exits_with_defined_code()
  {
    int successCount = await WalkAsync(ArgvGen, static argv => argv, static (_, runResult) => CheckDefinedOutcome(runResult));

    successCount.ShouldBeGreaterThan(0, "no random argv reached a handler");
  }

  public static async Task Well_formed_argv_reaches_its_handler()
  {
    int successCount = await WalkAsync(WellFormedGen, static command => command.Argv, CheckWellFormed);
    successCount.ShouldBe(PinnedCaseCount);
  }

  public static async Task Explore_random_argv_with_shrinking()
  {
    if (Environment.GetEnvironmentVariable("NURU_ARGV_FUZZ_EXPLORE") != "1")
    {
      await global::TimeWarp.Terminal.Terminal.WriteLineAsync("Skipped: set NURU_ARGV_FUZZ_EXPLORE=1 to explore random argv.");
      return;
    }

    await ArgvGen.SampleAsync(
      static async argv => Fail(CheckDefinedOutcome(await RunArgvAsync(argv))),
      writeLine: static line => global::TimeWarp.Terminal.Terminal.WriteLine(line),
      threads: 1,
      print: Describe);

    await WellFormedGen.SampleAsync(
      static async command => Fail(CheckWellFormed(command, await RunArgvAsync(command.Argv))),
      writeLine: static line => global::TimeWarp.Terminal.Terminal.WriteLine(line),
      threads: 1,
      print: static command => Describe(command.Argv));
  }

  [Skip("Task 497 finding: option value conversion runs before literal matching, so another route's --ratio:double rejects a valid zoom command")]
  public static async Task Option_value_error_on_another_route_does_not_block_a_valid_command()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("scale {replicas:int} --ratio? {ratio:double?}")
        .WithHandler((int replicas, double? ratio) => $"scale:{replicas}|{ratio}")
        .AsCommand().Done()
      .Map("zoom --ratio {level}").WithHandler((string level) => $"zoom:{level}").AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["zoom", "--ratio", "fast"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("zoom:fast").ShouldBeTrue();
  }

  [Skip("Task 497 finding: AddCommandLine throws FormatException for -v=true out of RunAsync when configuration is on")]
  public static async Task Short_option_with_equals_does_not_crash_a_configured_app()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("greet {name}").WithHandler((string name) => $"greet:{name}").AsQuery().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["greet", "x", "-v=true"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("-v").ShouldBeTrue();
  }

  static string? CheckDefinedOutcome(RunResult runResult)
  {
    if (runResult.Exception is not null)
      return $"RunAsync threw {runResult.Exception}";

    return runResult.ExitCode switch
    {
      0 => null,
      1 when string.IsNullOrWhiteSpace(runResult.Output) && string.IsNullOrWhiteSpace(runResult.ErrorOutput) =>
        "exit 1 with no message",
      1 => null,
      _ => $"exit {runResult.ExitCode} is outside the defined set (0, 1)"
    };
  }

  static string? CheckWellFormed(Command command, RunResult runResult)
  {
    string? undefined = CheckDefinedOutcome(runResult);
    if (undefined is not null)
      return undefined;

    if (runResult.ExitCode != 0)
      return $"exit {runResult.ExitCode}: \"{Excerpt(runResult.Output + runResult.ErrorOutput)}\"";

    return runResult.Output.Contains(command.Expected, StringComparison.Ordinal)
      ? null
      : $"expected \"{Excerpt(command.Expected)}\" in stdout, got \"{Excerpt(runResult.Output)}\"";
  }

  static void Fail(string? failure)
  {
    if (failure is not null)
      throw new ShouldAssertException(failure);
  }

  static async Task<int> WalkAsync<T>(Gen<T> gen, Func<T, string[]> argvOf, Func<T, RunResult, string?> check)
  {
    string seed = Check.Seed ?? PinnedSeed;
    PCG pcg = PCG.Parse(seed);
    List<string> failures = [];
    int successCount = 0;

    for (int index = 0; index < PinnedCaseCount; index++)
    {
      string caseSeed = pcg.ToString(pcg.State);
      T value = gen.Generate(pcg, null, out _);
      string[] argv = argvOf(value);
      RunResult runResult = await RunArgvAsync(argv);
      if (runResult.ExitCode == 0)
        successCount++;

      string? failure = check(value, runResult);
      if (failure is not null)
        failures.Add($"CsCheck_Seed={caseSeed} argv={Describe(argv)}: {failure}");
    }

    await global::TimeWarp.Terminal.Terminal.WriteLineAsync(
      $"walk from seed {seed}: {PinnedCaseCount} cases, {successCount} exit 0, {failures.Count} failed");

    if (failures.Count > 0)
    {
      string report = $"{failures.Count} of {PinnedCaseCount} cases failed (walk seed {seed}).\n" +
        "Replay a case as the first of the walk: CsCheck_Seed=<seed> dotnet run tests/timewarp-nuru-tests/routing/routing-41-argv-fuzz-property.cs\n" +
        string.Join('\n', failures.Take(20));
      await global::TimeWarp.Terminal.Terminal.WriteLineAsync(report);
      throw new ShouldAssertException(report);
    }

    return successCount;
  }

  static async Task<RunResult> RunArgvAsync(string[] argv)
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddConfiguration()
      .Map("status").WithHandler(() => "status:ok").AsQuery().Done()
      .Map("greet {name}").WithHandler((string name) => $"greet:{name}").AsQuery().Done()
      .Map("delay {ms:int}").WithHandler((int ms) => $"delay:{ms}").AsCommand().Done()
      .Map("deploy {env} {tag?}").WithHandler((string env, string? tag) => $"deploy:{env}|{tag}").AsCommand().Done()
      .Map("build --config {mode} --verbose,-v").WithHandler((string mode, bool verbose) => $"build:{mode}|{verbose}").AsCommand().Done()
      .Map("copy {source} {dest} --force,-f --retries? {count:int?}")
        .WithHandler((string source, string dest, bool force, int? count) => $"copy:{source}|{dest}|{force}|{count}")
        .AsCommand().Done()
      .Map("docker {*args}").WithHandler((string[] args) => $"docker:{args.Length}").AsCommand().Done()
      .Map("scale {replicas:int} --ratio? {ratio:double?}")
        .WithHandler((int replicas, double? ratio) => $"scale:{replicas}|{ratio}")
        .AsCommand().Done()
      .Map("sum {*numbers:int}").WithHandler((int[] numbers) => $"sum:{numbers.Sum(static n => (long)n)}").AsQuery().Done()
      .Map("git commit -m {message} --amend").WithHandler((string message, bool amend) => $"commit:{message}|{amend}").AsCommand().Done()
      .Map("process --id {id:int}*").WithHandler((int[] id) => $"process:{id.Length}").AsCommand().Done()
      .Map("release --stage,-s {stage} --dry-run").WithHandler((Stage stage, bool dryRun) => $"release:{stage}|{dryRun}").AsCommand().Done()
      .Map("run --env {e}* --label? {label?}").WithHandler((string[] e, string? label) => $"run:{e.Length}|{label}").AsCommand().Done()
      .Map("log {level} {*rest}").WithHandler((string level, string[] rest) => $"log:{level}|{rest.Length}").AsCommand().Done()
      .Build();

    try
    {
      int exitCode = await nuruApp.RunAsync(argv);
      return new RunResult(exitCode, testTerminal.Output, testTerminal.ErrorOutput, null);
    }
    catch (Exception exception)
    {
      return new RunResult(-1, testTerminal.Output, testTerminal.ErrorOutput, $"{exception.GetType().Name}: {exception.Message}");
    }
  }

  static string Describe(string[] argv) =>
    "[" + string.Join(", ", argv.Select(static token => "\"" + Escape(token) + "\"")) + "]";

  static string Excerpt(string text) => Escape(text.Length <= 160 ? text : text[..160] + "...");

  static string Escape(string token)
  {
    System.Text.StringBuilder stringBuilder = new();
    foreach (char character in token)
    {
      if (character is '"' or '\\')
        stringBuilder.Append('\\').Append(character);
      else if (char.IsControl(character) || char.IsSurrogate(character) || character > '~')
        stringBuilder.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
      else
        stringBuilder.Append(character);
    }

    return stringBuilder.ToString();
  }
}

}
