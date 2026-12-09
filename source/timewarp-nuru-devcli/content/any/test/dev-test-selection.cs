#region Purpose
// The selection options `dev test` takes, with Jaribu's names and meanings:
// --filter, --filter-tag, --exclude-tag, --filter-class and --filter-method.
#endregion
#region Design
// DevTestSelection carries what the caller passed, unchanged except that blank values and
// blank tags are dropped. UsedDevTestOptions says which options carry a value, so DevTestSession can
// compare it with the runner's SupportedDevTestOptions and refuse the run before anything starts.
// A runner never sees an option it did not declare: requirement 5 is enforced here, not
// left to each runner. OptionNames lists the command-line names of a set of options, comma
// separated, in declaration order. Create trims values and treats blank strings as not passed.
#endregion

namespace DevCli;

[Flags]
internal enum DevTestOptions
{
  None = 0,

  Filter = 1,

  FilterTag = 2,

  ExcludeTag = 4,

  FilterClass = 8,

  FilterMethod = 16,

  All = Filter | FilterTag | ExcludeTag | FilterClass | FilterMethod
}

internal sealed record DevTestSelection
(
  string? Filter,
  IReadOnlyList<string> FilterTags,
  IReadOnlyList<string> ExcludeTags,
  string? FilterClass,
  string? FilterMethod
)
{
  public static DevTestSelection EmptyDevTestSelection { get; } = new(null, [], [], null, null);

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
