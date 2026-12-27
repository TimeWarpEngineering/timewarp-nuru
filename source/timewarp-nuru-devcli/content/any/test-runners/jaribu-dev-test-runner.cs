#region Purpose
// The ready-made `dev test` runner for repos whose tests are Jaribu runfiles.
#endregion
#region Design
// A Jaribu runfile (`return await RunAllTests();`) runs alone with `dotnet run --file`, so
// one file and the full suite are the same call: the suite is the repo's runner runfile.
// Each runs from the repo root, with the extra environment the repo passes (nuru's
// NURU_CI_PHASE and coverage variables) and its output streamed.
// Match dev build's Release default. The SDK runfile cache can miss library edits when a
// ProjectReference comes from Directory.Build.props, so always ask MSBuild to check inputs.
//
// In runfile mode Jaribu reads its tag filters from JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG
// (comma lists), and those reach a multi-mode suite and the runfiles it starts. That is all a
// runfile honours. --filter, --filter-class and --filter-method are Jaribu's MTP adapter
// options (`dotnet test`); RunAllTests does not read them. So this runner supports only the
// two tag options and DevTestSession refuses the other three. The suite runfile is relative to the
// repo root or a full path, and the extra environment is set on every run it starts. An option not
// passed adds no variable, so a value already in the environment (a CI leg's JARIBU_FILTER_TAG)
// still applies. A tag that contains a comma
// cannot be passed through a comma list, so it throws instead of turning into two tags.
//
// Not compiled by the package's build props: a repo that does not use Jaribu would fail CA1812
// on an internal class it never constructs. A repo compiles it from content/any/test-runners/.
#endregion

namespace DevCli;

internal sealed class JaribuDevTestRunner : IDevTestRunner
{
  public const string FilterTagVariable = "JARIBU_FILTER_TAG";

  public const string ExcludeTagVariable = "JARIBU_EXCLUDE_TAG";

  private readonly string SuiteRunfile;
  private readonly IReadOnlyDictionary<string, string> RunEnvironment;

  private readonly string Configuration;

  public JaribuDevTestRunner
  (
    string suiteRunfile,
    IReadOnlyDictionary<string, string>? environment = null,
    string configuration = "Release"
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(suiteRunfile);
    ArgumentException.ThrowIfNullOrWhiteSpace(configuration);
    Configuration = configuration;
    SuiteRunfile = suiteRunfile;
    RunEnvironment = environment ?? new Dictionary<string, string>(StringComparer.Ordinal);
  }

  public string Name => "jaribu";

  public DevTestOptions SupportedDevTestOptions => DevTestOptions.FilterTag | DevTestOptions.ExcludeTag;

  public ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devTestContext);
    return RunAsync(Path.GetFullPath(SuiteRunfile, devTestContext.RepoRoot), devTestContext, cancellationToken);
  }

  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    ArgumentNullException.ThrowIfNull(devTestContext);
    return RunAsync(filePath, devTestContext, cancellationToken);
  }

  public static IReadOnlyDictionary<string, string> SelectionVariables(DevTestSelection devTestSelection)
  {
    ArgumentNullException.ThrowIfNull(devTestSelection);

    Dictionary<string, string> variables = [];
    AddTags(variables, FilterTagVariable, "--filter-tag", devTestSelection.FilterTags);
    AddTags(variables, ExcludeTagVariable, "--exclude-tag", devTestSelection.ExcludeTags);
    return variables;
  }

  private async ValueTask<int> RunAsync(string runfile, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    if (!File.Exists(runfile))
    {
      throw new FileNotFoundException($"Jaribu runfile not found: {runfile}", runfile);
    }

    return await CreateRun(runfile, devTestContext).RunAsync(cancellationToken).ConfigureAwait(false);
  }

  internal CommandResult CreateRun(string runfile, DevTestContext devTestContext)
  {
    DotNetRunBuilder dotNetRunBuilder = DotNet.Run()
      .WithConfiguration(Configuration)
      .WithNoCache()
      .WithTarget(RunTarget.File(runfile))
      .WithWorkingDirectory(devTestContext.RepoRoot)
      .WithNoValidation();

    foreach (KeyValuePair<string, string> environmentKeyValuePair in RunEnvironment.Concat(SelectionVariables(devTestContext.DevTestSelection)))
    {
      dotNetRunBuilder = dotNetRunBuilder.WithEnvironmentVariable(environmentKeyValuePair.Key, environmentKeyValuePair.Value);
    }

    return dotNetRunBuilder.Build();
  }

  private static void AddTags(Dictionary<string, string> variables, string variable, string option, IReadOnlyList<string> tags)
  {
    if (tags.Count == 0)
    {
      return;
    }

    string? withComma = tags.FirstOrDefault(tag => tag.Contains(',', StringComparison.Ordinal));
    if (withComma is not null)
    {
      throw new ArgumentException($"{option} '{withComma}' contains a comma; Jaribu reads {variable} as a comma list.", nameof(tags));
    }

    variables[variable] = string.Join(",", tags);
  }
}
