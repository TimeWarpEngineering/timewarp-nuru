#region Purpose
// Shared helper for building route pattern display strings.
// Extracted to avoid duplication between help-emitter.cs and route-help-emitter.cs
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class HelpPatternHelper
{
  public static string BuildPatternDisplay(RouteDefinition routeDefinition)
  {
    StringBuilder patternStringBuilder = new();

    if (!string.IsNullOrEmpty(routeDefinition.GroupPrefix))
    {
      patternStringBuilder.Append(routeDefinition.GroupPrefix);
      patternStringBuilder.Append(' ');
    }

    foreach (SegmentDefinition segmentDefinition in routeDefinition.SegmentsEquatableArray)
    {
      switch (segmentDefinition)
      {
        case LiteralDefinition literalDefinition:
          patternStringBuilder.Append(literalDefinition.Value);
          patternStringBuilder.Append(' ');
          break;

        case ParameterDefinition parameterDefinition:
          if (parameterDefinition.IsRaw)
          {
            patternStringBuilder.Append($"{{**{parameterDefinition.Name}}} ");
          }
          else if (parameterDefinition.IsCatchAll)
          {
            patternStringBuilder.Append($"{{*{parameterDefinition.Name}}} ");
          }
          else if (parameterDefinition.IsOptional)
          {
            patternStringBuilder.Append($"[{parameterDefinition.Name}] ");
          }
          else
          {
            patternStringBuilder.Append($"{{{parameterDefinition.Name}}} ");
          }

          break;

        case OptionDefinition optionDefinition:
          string optionDisplay = (optionDefinition.LongForm, optionDefinition.ShortForm) switch
          {
            (not null, not null) => $"--{optionDefinition.LongForm},-{optionDefinition.ShortForm}",
            (not null, null) => $"--{optionDefinition.LongForm}",
            (null, not null) => $"-{optionDefinition.ShortForm}",
            _ => "[invalid option]"
          };

          if (optionDefinition.ExpectsValue)
          {
            optionDisplay += $" {{{optionDefinition.ParameterName ?? "value"}}}";
          }

          if (optionDefinition.IsOptional)
          {
            patternStringBuilder.Append($"[{optionDisplay}] ");
          }
          else
          {
            patternStringBuilder.Append($"{optionDisplay} ");
          }

          break;

        case EndOfOptionsSeparatorDefinition:
          patternStringBuilder.Append("-- ");
          break;
      }
    }

    return patternStringBuilder.ToString().Trim();
  }
}
