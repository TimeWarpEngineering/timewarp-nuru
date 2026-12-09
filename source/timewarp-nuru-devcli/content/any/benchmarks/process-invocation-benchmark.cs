#region Purpose
// A ready-made IDevBenchmark: publish one project from each tree and
// time one invocation of the published executable per sample. Cold-start and
// whole-command benchmarks need nothing more than this.
#endregion
#region Design
// PrepareAsync runs (through DotNet.Publish) `dotnet publish <tree>/<project> -c Release -r <host rid> -o
// <tree output>`, with -p:PublishAot=true when PublishAot is set. The host RID comes
// from RuntimeInformation.RuntimeIdentifier, so a project that pins its own
// RuntimeIdentifier is overridden for the machine the run is on.
// GeneratePackageOnBuild=false: a referenced packable project would otherwise try to
// pack from its default bin/ path, which -o leaves empty.
//
// MeasureAsync times one process start to exit with Stopwatch, in milliseconds. A
// non-zero exit throws: a crashing build is not a fast build.
//
// ProjectPath is relative to a tree root and uses forward slashes. ExecutableName is the published
// file name without an extension. The same Arguments are used for every invocation.
#endregion

namespace DevCli;

internal sealed class ProcessInvocationBenchmark : IDevBenchmark
{
  public ProcessInvocationBenchmark
  (
    string name,
    string description,
    string projectPath,
    string executableName,
    IReadOnlyList<string> arguments,
    bool publishAot = true
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);
    ArgumentException.ThrowIfNullOrWhiteSpace(executableName);
    ArgumentNullException.ThrowIfNull(arguments);
    Name = name;
    Description = description ?? string.Empty;
    ProjectPath = projectPath;
    ExecutableName = executableName;
    Arguments = arguments;
    PublishAot = publishAot;
  }

  public string Name { get; }

  public string Description { get; }

  public string Unit => "ms";

  public string ProjectPath { get; }

  public string ExecutableName { get; }

  public IReadOnlyList<string> Arguments { get; }

  public bool PublishAot { get; }

  public async ValueTask<IDevBenchmarkSide> PrepareAsync(DevBenchmarkTree tree, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(tree);
    string project = Path.Combine(tree.Root, ProjectPath.Replace('/', Path.DirectorySeparatorChar));
    if (!File.Exists(project))
    {
      throw new InvalidOperationException($"{Name}: {ProjectPath} does not exist in the {tree.Label} tree ({tree.Root}).");
    }

    DotNetPublishBuilder publishDotNetPublishBuilder = DotNet.Publish(project)
      .WithConfiguration("Release")
      .WithRuntime(System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier)
      .WithOutput(tree.OutputDirectory)
      .WithProperty("GeneratePackageOnBuild", "false")
      .WithWorkingDirectory(tree.Root)
      .WithNoValidation();
    if (PublishAot)
    {
      publishDotNetPublishBuilder = publishDotNetPublishBuilder.WithProperty("PublishAot", "true");
    }

    CommandOutput publishCommandOutput = await publishDotNetPublishBuilder.CaptureAsync(cancellationToken).ConfigureAwait(false);

    if (publishCommandOutput.ExitCode != 0)
    {
      throw new InvalidOperationException
      (
        $"{Name}: dotnet publish failed in the {tree.Label} tree (exit {publishCommandOutput.ExitCode}).\n{publishCommandOutput.Stdout}\n{publishCommandOutput.Stderr}".TrimEnd()
      );
    }

    string executable = Path.Combine(tree.OutputDirectory, ExecutableName + (OperatingSystem.IsWindows() ? ".exe" : string.Empty));
    if (!File.Exists(executable))
    {
      throw new InvalidOperationException($"{Name}: publish succeeded but {executable} is missing.");
    }

    return new Side(executable, Arguments, Name);
  }

  private sealed class Side(string executable, IReadOnlyList<string> arguments, string name) : IDevBenchmarkSide
  {
    public async ValueTask<double> MeasureAsync(CancellationToken cancellationToken)
    {
      long start = Stopwatch.GetTimestamp();
      CommandOutput measureCommandOutput = await Shell.Builder(executable)
        .WithArguments([.. arguments])
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
      TimeSpan elapsed = Stopwatch.GetElapsedTime(start);

      if (measureCommandOutput.ExitCode != 0)
      {
        throw new InvalidOperationException($"{name}: {executable} exited {measureCommandOutput.ExitCode}. {measureCommandOutput.Stderr.Trim()}");
      }

      return elapsed.TotalMilliseconds;
    }
  }
}
