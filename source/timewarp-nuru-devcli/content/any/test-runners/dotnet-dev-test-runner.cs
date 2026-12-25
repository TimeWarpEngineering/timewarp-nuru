#region Purpose
// Run the solution's Release tests with dotnet test.
#endregion
#region Design
// Jaribu's MTP adapter reads --filter-class after the SDK argument separator.
// A source file alone does not identify a project or a class.
#endregion

namespace DevCli;

internal sealed class DotNetDevTestRunner : IDevTestRunner
{
  public string Name => "dotnet test";

  public DevTestOptions SupportedDevTestOptions => DevTestOptions.FilterClass;

  internal static CommandResult CreateTest(DevTestContext devTestContext)
  {
    ArgumentNullException.ThrowIfNull(devTestContext);
    DotNetTestBuilder dotNetTestBuilder = DotNet.Test()
      .WithConfiguration("Release")
      .WithWorkingDirectory(devTestContext.RepoRoot)
      .WithNoValidation();

    if (devTestContext.DevTestSelection.FilterClass is string filterClass)
    {
      dotNetTestBuilder.WithArguments("--", "--filter-class", filterClass);
    }

    return dotNetTestBuilder.Build();
  }

  public async ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken) =>
    await CreateTest(devTestContext).RunAsync(cancellationToken).ConfigureAwait(false);

  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    Terminal.WriteErrorLine("dev test: dotnet test cannot select source files. Use --filter-class instead.");
    return ValueTask.FromResult(1);
  }
}
