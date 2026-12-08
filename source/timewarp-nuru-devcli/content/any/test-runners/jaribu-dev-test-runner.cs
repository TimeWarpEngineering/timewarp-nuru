#region Purpose
// The ready-made `dev test` runner for repos whose tests are Jaribu runfiles (kanban task 614).
#endregion
#region Design
// A Jaribu runfile (`return await RunAllTests();`) runs alone with `dotnet run --file`, so
// one file and the full suite are the same call: the suite is the repo's runner runfile.
// Each runs from the repo root, with the extra environment the repo passes (nuru's
// NURU_CI_PHASE and coverage variables) and its output streamed.
//
// In runfile mode Jaribu reads its tag filters from JARIBU_FILTER_TAG and JARIBU_EXCLUDE_TAG
// (comma lists), and those reach a multi-mode suite and the runfiles it starts. That is all a
// runfile honours. --filter, --filter-class and --filter-method are Jaribu's MTP adapter
// options (`dotnet test`); RunAllTests does not read them. So this runner supports only the
// two tag options and DevTestSession refuses the other three. A tag that contains a comma
// cannot be passed through a comma list, so it throws instead of turning into two tags.
//
// Not compiled by the package's build props: a repo that does not use Jaribu would fail CA1812
// on an internal class it never constructs. A repo compiles it from content/any/test-runners/.
#endregion

namespace DevCli;

/// <summary>Runs Jaribu runfiles with <c>dotnet run --file</c> for <c>dev test</c>.</summary>
internal sealed class JaribuDevTestRunner : IDevTestRunner
{
  /// <summary>Jaribu's include-tag variable (comma list).</summary>
  public const string FilterTagVariable = "JARIBU_FILTER_TAG";

  /// <summary>Jaribu's exclude-tag variable (comma list).</summary>
  public const string ExcludeTagVariable = "JARIBU_EXCLUDE_TAG";

  private readonly string SuiteRunfile;
  private readonly IReadOnlyDictionary<string, string> RunEnvironment;

  /// <summary>
  /// A runner whose full suite is <paramref name="suiteRunfile"/> (relative to the repo root,
  /// or a full path). <paramref name="environment"/> is set on every run it starts.
  /// </summary>
  public JaribuDevTestRunner(string suiteRunfile, IReadOnlyDictionary<string, string>? environment = null)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(suiteRunfile);
    SuiteRunfile = suiteRunfile;
    RunEnvironment = environment ?? new Dictionary<string, string>(StringComparer.Ordinal);
  }

  /// <inheritdoc />
  public string Name => "jaribu";

  /// <inheritdoc />
  public DevTestOptions SupportedDevTestOptions => DevTestOptions.FilterTag | DevTestOptions.ExcludeTag;

  /// <inheritdoc />
  public ValueTask<int> RunSuiteAsync(DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devTestContext);
    return RunAsync(Path.GetFullPath(SuiteRunfile, devTestContext.RepoRoot), devTestContext, cancellationToken);
  }

  /// <inheritdoc />
  public ValueTask<int> RunFileAsync(string filePath, DevTestContext devTestContext, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
    ArgumentNullException.ThrowIfNull(devTestContext);
    return RunAsync(filePath, devTestContext, cancellationToken);
  }

  /// <summary>
  /// The Jaribu variables for <paramref name="devTestSelection"/>: a comma list per tag option
  /// that was passed. An option not passed adds nothing, so a value already in the
  /// environment (a CI leg's JARIBU_FILTER_TAG) still applies.
  /// </summary>
  /// <exception cref="ArgumentException">A tag contains a comma.</exception>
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

    DotNetRunBuilder dotNetRunBuilder = DotNet.Run()
      .WithFile(runfile)
      .WithWorkingDirectory(devTestContext.RepoRoot)
      .WithNoValidation();

    foreach (KeyValuePair<string, string> environmentKeyValuePair in RunEnvironment.Concat(SelectionVariables(devTestContext.DevTestSelection)))
    {
      dotNetRunBuilder = dotNetRunBuilder.WithEnvironmentVariable(environmentKeyValuePair.Key, environmentKeyValuePair.Value);
    }

    return await dotNetRunBuilder.RunAsync(cancellationToken).ConfigureAwait(false);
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
