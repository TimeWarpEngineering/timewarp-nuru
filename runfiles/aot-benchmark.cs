#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru.Tools

#region Purpose
// Builds each CLI framework benchmark project as Native AOT, records which frameworks compile, measures binary
// sizes, benchmarks cold start with hyperfine, and writes a markdown report.
// Options: --skip-build runs only the benchmarks; --build-only skips them.
#endregion

#region Design
// Relative paths resolve from the script directory, so the script works from any working directory.
// Build failures keep only the relevant error line, not the full command output, and the report lists them separately.
// The hyperfine command line is run through bash so its argument quoting is parsed correctly.
// Hyperfine is optional: when it is not installed the benchmark phase is skipped and the report omits its results.
#endregion

using System.Globalization;
using System.Text;

bool skipBuild = args.Contains("--skip-build");
bool buildOnly = args.Contains("--build-only");

string scriptDir = (AppContext.GetData("EntryPointFileDirectoryPath") as string)!;
Directory.SetCurrentDirectory(scriptDir);

string aotBenchmarksDir = Path.GetFullPath("../benchmarks/aot-benchmarks");
string publishDir = Path.Combine(aotBenchmarksDir, "publish");
string resultsDir = Path.Combine(aotBenchmarksDir, "results");
string benchmarkArgs = "--str hello -i 13 -b";

string[] projects =
[
    "bench-consoleappframework",
    "bench-systemcommandline",
    "bench-clifx",
    "bench-mcmaster",
    "bench-nuru",
    "bench-powerargs",
    "bench-commandlineparser",
    "bench-cocona",
    "bench-coconalite",
    "bench-spectreconsole"
];

Dictionary<string, (bool Success, string? Error, long? SizeBytes)> buildResults = [];

WriteLine("╔══════════════════════════════════════════════════════════════════╗");
WriteLine("║         AOT CLI Framework Benchmark Suite                        ║");
WriteLine("╚══════════════════════════════════════════════════════════════════╝");
WriteLine();

Directory.CreateDirectory(publishDir);
Directory.CreateDirectory(resultsDir);

if (!skipBuild)
{
    WriteLine("=== Phase 1: Building AOT Executables ===");
    WriteLine();

    foreach (string project in projects)
    {
        string projectDir = Path.Combine(aotBenchmarksDir, project);
        string projectOutputDir = Path.Combine(publishDir, project);
        string executablePath = Path.Combine(projectOutputDir, project);

        Write($"  Building {project,-30} ");

        try
        {
            if (Directory.Exists(projectOutputDir))
            {
                Directory.Delete(projectOutputDir, recursive: true);
            }

            CommandResult publishCommandResult = DotNet.Publish()
                .WithProject(projectDir)
                .WithConfiguration("Release")
                .WithOutput(projectOutputDir)
                .Build();

            int exitCode = await publishCommandResult.RunAsync();

            if (exitCode == 0 && File.Exists(executablePath))
            {
                FileInfo fileInfo = new(executablePath);
                string sizeStr = FormatFileSize(fileInfo.Length);
                WriteLine($"✓ {sizeStr,10}");
                buildResults[project] = (true, null, fileInfo.Length);
            }
            else
            {
                WriteLine("✗ FAILED");
                buildResults[project] = (false, "Build failed or executable not found", null);
            }
        }
        catch (Exception exception)
        {
            string errorMessage = exception.Message;
            int commandIndex = errorMessage.IndexOf("\n\nCommand:", StringComparison.Ordinal);
            if (commandIndex > 0)
            {
                errorMessage = errorMessage[..commandIndex].Trim();
            }
            if (errorMessage.StartsWith("Command execution failed", StringComparison.Ordinal))
            {
                errorMessage = "AOT publish failed (non-zero exit code)";
            }

            WriteLine($"✗ {errorMessage}");
            buildResults[project] = (false, errorMessage, null);
        }
    }

    WriteLine();
    WriteLine($"  Successful builds: {buildResults.Count(r => r.Value.Success)} / {projects.Length}");
    WriteLine();
}
else
{
    WriteLine("=== Skipping build phase (--skip-build) ===");
    WriteLine();

    foreach (string project in projects)
    {
        string executablePath = Path.Combine(publishDir, project, project);
        if (File.Exists(executablePath))
        {
            FileInfo fileInfo = new(executablePath);
            buildResults[project] = (true, null, fileInfo.Length);
        }
        else
        {
            buildResults[project] = (false, "Executable not found", null);
        }
    }
}

if (buildOnly)
{
    WriteLine("=== Build only mode (--build-only), skipping benchmarks ===");
    await GenerateReport();
    return;
}

WriteLine("=== Phase 2: Running Hyperfine Benchmark ===");
WriteLine();

List<string> successfulProjects = [.. buildResults
    .Where(r => r.Value.Success)
    .Select(r => r.Key)];

if (successfulProjects.Count == 0)
{
    WriteLine("  No successful builds to benchmark!");
    await GenerateReport();
    return;
}

CommandOutput hyperfineCheckCommandOutput = await Shell.Builder("bash")
    .WithArguments("-c", "type -P hyperfine")
    .WithNoValidation()
    .CaptureAsync();

if (hyperfineCheckCommandOutput.ExitCode != 0)
{
    WriteLine("  ERROR: hyperfine is not installed!");
    WriteLine("  Install with: sudo apt install hyperfine");
    await GenerateReport();
    return;
}

string hyperfineResultsFile = Path.Combine(resultsDir, $"hyperfine-{Guid.NewGuid():N}.md");
string hyperfineJsonFile = Path.ChangeExtension(hyperfineResultsFile, ".json");

StringBuilder hyperfineCmdStringBuilder = new();
hyperfineCmdStringBuilder.Append("hyperfine --warmup 3 --runs 100 --ignore-failure ");
hyperfineCmdStringBuilder.Append(CultureInfo.InvariantCulture, $"--export-markdown '{hyperfineResultsFile}' ");
hyperfineCmdStringBuilder.Append(CultureInfo.InvariantCulture, $"--export-json '{hyperfineJsonFile}' ");

foreach (string project in successfulProjects)
{
    string executablePath = Path.Combine(publishDir, project, project);
    hyperfineCmdStringBuilder.Append(CultureInfo.InvariantCulture, $"-n '{project}' '{executablePath} {benchmarkArgs}' ");
}

WriteLine($"  Benchmarking {successfulProjects.Count} frameworks with 100 runs each...");
WriteLine();

CommandResult hyperfineCommandResult = Shell.Builder("bash")
    .WithArguments("-c", hyperfineCmdStringBuilder.ToString())
    .Build();

try
{
    int exitCode = await hyperfineCommandResult.RunAsync();
    if (exitCode != 0 || !File.Exists(hyperfineResultsFile) || !File.Exists(hyperfineJsonFile))
    {
        WriteLine($"  ERROR: hyperfine exited with code {exitCode} without a successful pair of Markdown and JSON exports.");
        Environment.ExitCode = 1;
        await GenerateReport();
        return;
    }

    string markdown = await File.ReadAllTextAsync(hyperfineResultsFile);
    File.Move(hyperfineResultsFile, Path.Combine(resultsDir, "hyperfine-results.md"), overwrite: true);
    File.Move(hyperfineJsonFile, Path.Combine(resultsDir, "hyperfine-results.json"), overwrite: true);
    WriteLine();
    await GenerateReport(markdown);
}
finally
{
    File.Delete(hyperfineResultsFile);
    File.Delete(hyperfineJsonFile);
}

return;

async Task GenerateReport(string? hyperfineMarkdown = null)
{
    WriteLine("=== Phase 3: Generating Report ===");
    WriteLine();

    string timestamp = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    string reportPath = Path.Combine(resultsDir, timestamp + "-aot-benchmark.md");
    StringBuilder reportStringBuilder = new();

    reportStringBuilder.AppendLine("# AOT CLI Framework Benchmark Results");
    reportStringBuilder.AppendLine();
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"**Date:** {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"**Platform:** {Environment.OSVersion}");
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"**Runtime:** {Environment.Version}");
    reportStringBuilder.AppendLine();

    reportStringBuilder.AppendLine("## AOT Compatibility");
    reportStringBuilder.AppendLine();
    reportStringBuilder.AppendLine("| Framework | AOT Support | Binary Size | Notes |");
    reportStringBuilder.AppendLine("|-----------|-------------|-------------|-------|");

    foreach (string project in projects)
    {
        (bool success, string? error, long? size) = buildResults.GetValueOrDefault(project, (false, "Not built", null));
        string status = success ? "✓ Yes" : "✗ No";
        string sizeStr = size.HasValue ? FormatFileSize(size.Value) : "N/A";
        string notes = success ? "" : (error ?? "Build failed");
        reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"| {project} | {status} | {sizeStr} | {notes} |");
    }

    reportStringBuilder.AppendLine();

    List<KeyValuePair<string, (bool Success, string? Error, long? SizeBytes)>> successfulBuilds = [.. buildResults
        .Where(r => r.Value.Success && r.Value.SizeBytes.HasValue)
        .OrderBy(r => r.Value.SizeBytes!.Value)];

    if (successfulBuilds.Count > 0)
    {
        reportStringBuilder.AppendLine("## Binary Size Ranking");
        reportStringBuilder.AppendLine();
        reportStringBuilder.AppendLine("| Rank | Framework | Size |");
        reportStringBuilder.AppendLine("|------|-----------|------|");

        int rank = 1;
        foreach (KeyValuePair<string, (bool Success, string? Error, long? SizeBytes)> keyValuePair in successfulBuilds)
        {
            reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"| {rank} | {keyValuePair.Key} | {FormatFileSize(keyValuePair.Value.SizeBytes!.Value)} |");
            rank++;
        }

        reportStringBuilder.AppendLine();
    }

    if (hyperfineMarkdown is not null)
    {
        reportStringBuilder.AppendLine("## Cold Start Performance (hyperfine)");
        reportStringBuilder.AppendLine();
        reportStringBuilder.AppendLine(hyperfineMarkdown);
        reportStringBuilder.AppendLine();
    }

    List<KeyValuePair<string, (bool Success, string? Error, long? SizeBytes)>> failedBuilds = [.. buildResults
        .Where(r => !r.Value.Success)];

    if (failedBuilds.Count > 0)
    {
        reportStringBuilder.AppendLine("## Failed Builds (AOT Not Supported)");
        reportStringBuilder.AppendLine();
        foreach (KeyValuePair<string, (bool Success, string? Error, long? SizeBytes)> keyValuePair in failedBuilds)
        {
            reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"### {keyValuePair.Key}");
            reportStringBuilder.AppendLine();
            reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"**Error:** {keyValuePair.Value.Error ?? "Unknown error"}");
            reportStringBuilder.AppendLine();
        }
    }

    reportStringBuilder.AppendLine("## Summary");
    reportStringBuilder.AppendLine();
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"- **Total frameworks tested:** {projects.Length}");
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"- **AOT compatible:** {buildResults.Count(r => r.Value.Success)}");
    reportStringBuilder.AppendLine(CultureInfo.InvariantCulture, $"- **AOT incompatible:** {buildResults.Count(r => !r.Value.Success)}");
    reportStringBuilder.AppendLine();

    await File.WriteAllTextAsync(reportPath, reportStringBuilder.ToString());

    WriteLine($"  Report saved to: {reportPath}");
    WriteLine();

    WriteLine("╔══════════════════════════════════════════════════════════════════╗");
    WriteLine("║                           Summary                                ║");
    WriteLine("╠══════════════════════════════════════════════════════════════════╣");
    WriteLine($"║  AOT Compatible:   {buildResults.Count(r => r.Value.Success),3} / {projects.Length,-3}                                     ║");
    WriteLine($"║  AOT Incompatible: {buildResults.Count(r => !r.Value.Success),3} / {projects.Length,-3}                                     ║");
    WriteLine("╚══════════════════════════════════════════════════════════════════╝");
}

static string FormatFileSize(long bytes)
{
    string[] suffixes = ["B", "KB", "MB", "GB"];
    int suffixIndex = 0;
    double size = bytes;

    while (size >= 1024 && suffixIndex < suffixes.Length - 1)
    {
        size /= 1024;
        suffixIndex++;
    }

    return string.Format(CultureInfo.InvariantCulture, "{0:F1} {1}", size, suffixes[suffixIndex]);
}
