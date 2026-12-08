#region Purpose
// The selection options `dev test` takes (kanban task 614), with Jaribu's names and meanings:
// --filter, --filter-tag, --exclude-tag, --filter-class and --filter-method.
#endregion
#region Design
// DevTestSelection carries what the caller passed, unchanged except that blank values and
// blank tags are dropped. UsedDevTestOptions says which options carry a value, so DevTestSession can
// compare it with the runner's SupportedDevTestOptions and refuse the run before anything starts.
// A runner never sees an option it did not declare: requirement 5 is enforced here, not
// left to each runner.
#endregion

namespace DevCli;

/// <summary>The <c>dev test</c> selection options, as flags.</summary>
[Flags]
internal enum DevTestOptions
{
  /// <summary>No selection option.</summary>
  None = 0,

  /// <summary><c>--filter</c>: the framework's own filter expression.</summary>
  Filter = 1,

  /// <summary><c>--filter-tag</c>: run tests that carry any of these tags.</summary>
  FilterTag = 2,

  /// <summary><c>--exclude-tag</c>: skip tests that carry any of these tags.</summary>
  ExcludeTag = 4,

  /// <summary><c>--filter-class</c>: run classes whose full name contains this text.</summary>
  FilterClass = 8,

  /// <summary><c>--filter-method</c>: run methods whose name contains this text.</summary>
  FilterMethod = 16,

  /// <summary>Every selection option.</summary>
  All = Filter | FilterTag | ExcludeTag | FilterClass | FilterMethod
}

/// <summary>The selection options one <c>dev test</c> run passed.</summary>
/// <param name="Filter"><c>--filter</c>, or <see langword="null"/>.</param>
/// <param name="FilterTags">Every <c>--filter-tag</c> value, in order.</param>
/// <param name="ExcludeTags">Every <c>--exclude-tag</c> value, in order.</param>
/// <param name="FilterClass"><c>--filter-class</c>, or <see langword="null"/>.</param>
/// <param name="FilterMethod"><c>--filter-method</c>, or <see langword="null"/>.</param>
internal sealed record DevTestSelection
(
  string? Filter,
  IReadOnlyList<string> FilterTags,
  IReadOnlyList<string> ExcludeTags,
  string? FilterClass,
  string? FilterMethod
)
{
  /// <summary>No selection: the runner runs every test.</summary>
  public static DevTestSelection EmptyDevTestSelection { get; } = new(null, [], [], null, null);

  /// <summary>
  /// Builds a selection from raw option values. Blank strings count as not passed, and blank
  /// tags are dropped. Values are trimmed.
  /// </summary>
  public static DevTestSelection Create
  (
    string? filter,
    IEnumerable<string>? filterTags,
    IEnumerable<string>? excludeTags,
    string? filterClass,
    string? filterMethod
  )
  {
    return new DevTestSelection
    (
      Normalize(filter),
      Tags(filterTags),
      Tags(excludeTags),
      Normalize(filterClass),
      Normalize(filterMethod)
    );
  }

  /// <summary>The options this selection carries a value for.</summary>
  public DevTestOptions UsedDevTestOptions
  {
    get
    {
      DevTestOptions devTestOptions = DevTestOptions.None;
      if (Filter is not null)
      {
        devTestOptions |= DevTestOptions.Filter;
      }

      if (FilterTags.Count > 0)
      {
        devTestOptions |= DevTestOptions.FilterTag;
      }

      if (ExcludeTags.Count > 0)
      {
        devTestOptions |= DevTestOptions.ExcludeTag;
      }

      if (FilterClass is not null)
      {
        devTestOptions |= DevTestOptions.FilterClass;
      }

      if (FilterMethod is not null)
      {
        devTestOptions |= DevTestOptions.FilterMethod;
      }

      return devTestOptions;
    }
  }

  /// <summary>
  /// The command-line names of <paramref name="devTestOptions"/>, comma separated, in the
  /// order the options are declared (<c>--filter, --filter-tag</c>).
  /// </summary>
  public static string OptionNames(DevTestOptions devTestOptions)
  {
    List<string> names = [];
    if (devTestOptions.HasFlag(DevTestOptions.Filter))
    {
      names.Add("--filter");
    }

    if (devTestOptions.HasFlag(DevTestOptions.FilterTag))
    {
      names.Add("--filter-tag");
    }

    if (devTestOptions.HasFlag(DevTestOptions.ExcludeTag))
    {
      names.Add("--exclude-tag");
    }

    if (devTestOptions.HasFlag(DevTestOptions.FilterClass))
    {
      names.Add("--filter-class");
    }

    if (devTestOptions.HasFlag(DevTestOptions.FilterMethod))
    {
      names.Add("--filter-method");
    }

    return string.Join(", ", names);
  }

  private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

  private static string[] Tags(IEnumerable<string>? values) =>
    values is null ? [] : [.. values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim())];
}
