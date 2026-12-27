#region Purpose
// Emits forwarding and positional array construction for routes.
#endregion

#region Design
// - The AddServeRoute forward runs after argv parsing and type conversion (their errors stay local) and
//   before the handler check, so a CLI whose handler lives only in the server still forwards.
// - An alias route reuses the primary route's handler; the alias string fully replaces the group prefix and
//   pattern literals, so only non-literal segments need extra matching.
// - The option-forms set distinguishes option flags from option values (for example negative numbers).
// - The positional array includes `--` only when the route explicitly expects it; a token after `--` is never
//   an option value.
// - A raw catch-all positional array holds every token, including `--` and option-shaped tokens, read from
//   `__rawRouteArgs`.
// - Only a typo of a value-taking option owns the next token; a flag typo leaves it positional.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class RouteMatcherEmitter
{
  private static void EmitForward(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    string pattern = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern);
    stringBuilder.AppendLine($"      if (!fromRepl && await global::TimeWarp.Nuru.NuruForwarding.TryForwardAsync(app, \"{pattern}\", args, null, __forwardMode, cancellationToken).ConfigureAwait(false) is int __forwardedExit_{routeIndex})");
    stringBuilder.AppendLine($"        return __forwardedExit_{routeIndex};");
  }

  private static void EmitOptionFormsSet(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    List<string> forms = [];
    foreach (OptionDefinition optionDefinition in routeDefinition.Options)
    {
      if (optionDefinition.LongForm is not null)
        forms.Add($"\"--{optionDefinition.LongForm}\"");
      if (optionDefinition.ShortForm is not null)
        forms.Add($"\"-{optionDefinition.ShortForm}\"");
    }

    if (forms.Count > 0)
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __optionForms_{routeIndex} = [{string.Join(", ", forms)}];");
    }
    else
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __optionForms_{routeIndex} = [];");
    }
  }

  private static void EmitValueOptionFormsSet(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex)
  {
    List<string> forms = [];
    foreach (OptionDefinition optionDefinition in routeDefinition.Options.Where(eachOptionDefinition => !eachOptionDefinition.IsFlag))
    {
      if (optionDefinition.LongForm is not null)
        forms.Add($"\"--{optionDefinition.LongForm}\"");
      if (optionDefinition.ShortForm is not null)
        forms.Add($"\"-{optionDefinition.ShortForm}\"");
    }

    stringBuilder.AppendLine($"      global::System.Collections.Generic.HashSet<string> __valueOptionForms_{routeIndex} = [{string.Join(", ", forms)}];");
  }

  private static void EmitPositionalArrayConstruction(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, bool trackUnknownValues)
  {
    if (routeDefinition.HasRawCatchAll)
    {
      stringBuilder.AppendLine($"      string[] __positionalArgs_{routeIndex} = routeArgs;");
      return;
    }

    stringBuilder.AppendLine($"      string? __unknownOption_{routeIndex} = null;");
    stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string> __positionalList_{routeIndex} = [];");
    if (trackUnknownValues)
    {
      stringBuilder.AppendLine($"      global::System.Collections.Generic.List<string> __positionalNoValues_{routeIndex} = [];");
      stringBuilder.AppendLine($"      int __unknownAt_{routeIndex} = -2;");
      EmitValueOptionFormsSet(stringBuilder, routeDefinition, routeIndex);
    }

    stringBuilder.AppendLine("      for (int __i = 0; __i < routeArgs.Length; __i++)");
    stringBuilder.AppendLine("      {");

    if (!routeDefinition.HasEndOfOptions)
    {
      stringBuilder.AppendLine($"        if (__i == __endOfOptions_{routeIndex} && routeArgs[__i] == \"--\") continue;");
    }

    stringBuilder.AppendLine($"        if (__consumed_{routeIndex}.Contains(__i)) continue;");

    stringBuilder.AppendLine($"        if (__i < __endOfOptions_{routeIndex} && !__optionForms_{routeIndex}.Contains(routeArgs[__i]) && global::TimeWarp.Nuru.NuruUnknownOption.IsOptionLike(routeArgs[__i]))");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          __unknownOption_{routeIndex} ??= routeArgs[__i];");
    if (trackUnknownValues)
      stringBuilder.AppendLine($"          __unknownAt_{routeIndex} = global::TimeWarp.Nuru.NuruUnknownOption.TakesValue(routeArgs[__i], __optionForms_{routeIndex}, __valueOptionForms_{routeIndex}) ? __i : -2;");
    stringBuilder.AppendLine("          continue;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine($"        __positionalList_{routeIndex}.Add(routeArgs[__i]);");
    if (trackUnknownValues)
    {
      stringBuilder.AppendLine($"        if (__i != __unknownAt_{routeIndex} + 1 || __i >= __endOfOptions_{routeIndex}) __positionalNoValues_{routeIndex}.Add(routeArgs[__i]);");
    }

    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine($"      string[] __positionalArgs_{routeIndex} = [.. __positionalList_{routeIndex}];");
  }
}
