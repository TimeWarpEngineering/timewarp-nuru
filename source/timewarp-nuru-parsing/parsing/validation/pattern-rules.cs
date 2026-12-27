#region Purpose
// Apply the same positional, option and catch-all rules to parser and generator segments.
#endregion

#region Design
// Each consumer supplies its own diagnostic target. The public parser retains source spans,
// while the generator reports directly on a route. Options never consume a positional slot.
#endregion

namespace TimeWarp.Nuru;

internal abstract class PatternRules<T> where T : class
{
  private readonly HashSet<string> Names = [];
  private readonly Dictionary<string, string> ShortForms = [];
  private readonly Dictionary<string, string> LongForms = [];
  private readonly List<string> OptionalNames = [];
  private readonly List<(T Segment, string Name, bool Invalid)> RawParameters = [];
  private (T Segment, string Name)? Optional;
  private (T Segment, string Name)? CatchAll;
  private (T Segment, string Name)? FirstCatchAll;
  private T? PendingSeparator;
  private bool AfterSeparator;
  private bool ReportedRequired;
  private int ParameterCount;

  protected abstract void Duplicate(T segment, string name);
  protected abstract void Conflicting(T segment, string first, string second);
  protected abstract void FollowingCatchAll(T segment, string name, string following);
  protected abstract void Mixed(T segment, string name, List<string> optionalNames);
  protected abstract void Alias(T segment, string alias, string existing, bool isLongForm);
  protected abstract void Required(T segment, string optional, string required);
  protected abstract void InvalidSeparator(T segment, string reason);
  protected abstract void LateOption(T segment, string option);
  protected abstract void Raw(T segment, string name);

  protected void Parameter(T segment, string name, bool optional, bool catchAll, bool raw, bool typed)
  {
    ParameterCount++;
    if (!Names.Add(name))
      Duplicate(segment, name);

    Positional(name, catchAll);
    if (raw)
      RawParameters.Add((segment, name, !catchAll || typed));

    if (catchAll)
    {
      CatchAll = (segment, name);
      FirstCatchAll ??= CatchAll;
    }
    else if (optional)
    {
      if (Optional is { } previous)
        Conflicting(segment, previous.Name, name);
      Optional = (segment, name);
      ReportedRequired = false;
      OptionalNames.Add(name);
    }
    else
    {
      CheckRequired(name);
    }
  }

  protected void Literal(string value)
  {
    Positional($"'{value}'", false);
    CheckRequired(value);
  }

  private void CheckRequired(string name)
  {
    if (!ReportedRequired && Optional is { } previous)
    {
      Required(previous.Segment, previous.Name, name);
      ReportedRequired = true;
    }
  }

  private void Positional(string name, bool catchAll)
  {
    if (catchAll)
      PendingSeparator = null;
    else
      CheckSeparator();

    if (CatchAll is { } previous)
    {
      FollowingCatchAll(previous.Segment, previous.Name, name);
      CatchAll = null;
    }
  }

  protected void Option(T segment, string? longForm, string? shortForm, string? parameterName)
  {
    CheckSeparator();
    if (AfterSeparator)
      LateOption(segment, longForm ?? $"-{shortForm}");
    if (parameterName is not null && !Names.Add(parameterName))
      Duplicate(segment, parameterName);
    if (shortForm is not null && !ShortForms.TryAdd(shortForm, longForm ?? shortForm))
      Alias(segment, shortForm, ShortForms[shortForm], false);
    if (longForm is not null && !LongForms.TryAdd(longForm, longForm))
      Alias(segment, longForm, longForm, true);
  }

  protected void Separator(T segment)
  {
    CheckSeparator();
    PendingSeparator = segment;
    AfterSeparator = true;
  }

  private void CheckSeparator()
  {
    if (PendingSeparator is not null)
      InvalidSeparator(PendingSeparator, "must be followed by a catch-all parameter");
    PendingSeparator = null;
  }

  protected void Finish()
  {
    CheckSeparator();
    if (FirstCatchAll is { } first && OptionalNames.Count > 0)
      Mixed(first.Segment, first.Name, OptionalNames);

    foreach ((T segment, string name, bool invalid) in RawParameters)
    {
      if (invalid || ParameterCount > 1 || ShortForms.Count > 0 || LongForms.Count > 0 || AfterSeparator)
        Raw(segment, name);
    }
  }
}
