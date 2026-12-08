#region Purpose
// Runs one `dev test` invocation against a runner and prints the result (kanban task 614).
#endregion
#region Design
// Takes the runner as a parameter so tests drive it with a fake; TestCommand passes
// DevTestRunners.For(command). The checks come first and nothing runs when one fails:
// no runner registered, a selection option the runner does not support (named in the
// message), or a named file that does not exist. With no files the runner runs the full
// suite and its exit code is the result. With files, each runs alone, one after another, in
// the order given (no parallel launch: runfiles that share projects would hit MSB3026 file
// locks). Every file runs even after one fails, so one run shows every result. Each file
// gets a PASS or FAIL line with its wall time, then a summary line and the failed files
// again. The exit code is 1 when any file failed. File names print as the caller typed
// them; the runner gets the full path. Cancellation stops between files.
#endregion

namespace DevCli;

/// <summary>Runs <c>dev test</c> for a set of files, or the full suite, with one runner.</summary>
internal static class DevTestSession
{
  /// <summary>The start of the message printed when the repo registered no runner.</summary>
  public const string NoRunnerLine = "dev test: no test runner registered";

  /// <summary>
  /// Runs <paramref name="files"/> one at a time in order, or the full suite when there are
  /// none, with <paramref name="devTestRunner"/>.
  /// </summary>
  /// <returns>0 when everything passed, otherwise non-zero.</returns>
  public static async Task<int> RunAsync
  (
    IDevTestRunner? devTestRunner,
    IReadOnlyList<string> files,
    DevTestContext devTestContext,
    ITerminal terminal,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(files);
    ArgumentNullException.ThrowIfNull(devTestContext);
    ArgumentNullException.ThrowIfNull(terminal);

    if (devTestRunner is null)
    {
      terminal.WriteErrorLine(
        $"{NoRunnerLine}. Implement DevTestRunners.ConfigureRunner in tools/dev-cli " +
        "(see the TimeWarp.Nuru.DevCli readme, `dev test`).");
      return 1;
    }

    DevTestOptions unsupportedDevTestOptions = devTestContext.DevTestSelection.UsedDevTestOptions & ~devTestRunner.SupportedDevTestOptions;
    if (unsupportedDevTestOptions != DevTestOptions.None)
    {
      terminal.WriteErrorLine(
        $"dev test: the {devTestRunner.Name} runner does not support {DevTestSelection.OptionNames(unsupportedDevTestOptions)}. Nothing ran.");
      string supported = devTestRunner.SupportedDevTestOptions == DevTestOptions.None
        ? "none"
        : DevTestSelection.OptionNames(devTestRunner.SupportedDevTestOptions);
      terminal.WriteErrorLine($"dev test: {devTestRunner.Name} supports: {supported}");
      return 1;
    }

    if (files.Count == 0)
    {
      return await RunSuiteAsync(devTestRunner, devTestContext, terminal, cancellationToken).ConfigureAwait(false);
    }

    List<string> missing = [.. files.Where(file => !File.Exists(Path.GetFullPath(file)))];
    if (missing.Count > 0)
    {
      foreach (string file in missing)
      {
        terminal.WriteErrorLine($"dev test: test file not found: {file}");
      }

      terminal.WriteErrorLine("dev test: nothing ran.");
      return 1;
    }

    return await RunFilesAsync(devTestRunner, files, devTestContext, terminal, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<int> RunSuiteAsync
  (
    IDevTestRunner devTestRunner,
    DevTestContext devTestContext,
    ITerminal terminal,
    CancellationToken cancellationToken
  )
  {
    terminal.WriteLine($"dev test: full suite with the {devTestRunner.Name} runner");
    Stopwatch stopwatch = Stopwatch.StartNew();
    int exitCode = await devTestRunner.RunSuiteAsync(devTestContext, cancellationToken).ConfigureAwait(false);
    string elapsed = Seconds(stopwatch.Elapsed);

    terminal.WriteLine(
      exitCode == 0
        ? $"dev test: full suite passed ({elapsed})"
        : $"dev test: full suite failed (exit {exitCode}, {elapsed})");
    return exitCode;
  }

  private static async Task<int> RunFilesAsync
  (
    IDevTestRunner devTestRunner,
    IReadOnlyList<string> files,
    DevTestContext devTestContext,
    ITerminal terminal,
    CancellationToken cancellationToken
  )
  {
    terminal.WriteLine($"dev test: {files.Count} file(s) with the {devTestRunner.Name} runner, one at a time");
    List<string> failed = [];

    for (int index = 0; index < files.Count; index++)
    {
      cancellationToken.ThrowIfCancellationRequested();

      string file = files[index];
      terminal.WriteLine($"dev test: [{index + 1}/{files.Count}] {file}");
      Stopwatch stopwatch = Stopwatch.StartNew();
      int exitCode = await devTestRunner.RunFileAsync(Path.GetFullPath(file), devTestContext, cancellationToken).ConfigureAwait(false);
      string elapsed = Seconds(stopwatch.Elapsed);

      if (exitCode == 0)
      {
        terminal.WriteLine($"PASS {file} ({elapsed})");
      }
      else
      {
        terminal.WriteLine($"FAIL {file} (exit {exitCode}, {elapsed})");
        failed.Add(file);
      }
    }

    terminal.WriteLine($"dev test: {files.Count - failed.Count} passed, {failed.Count} failed");
    foreach (string file in failed)
    {
      terminal.WriteLine($"  FAIL {file}");
    }

    return failed.Count > 0 ? 1 : 0;
  }

  private static string Seconds(TimeSpan elapsed) =>
    elapsed.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s";
}
