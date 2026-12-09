#region Purpose
// Emits --json-args peel, parse, candidate selection, and reflection-free binding. The path runs only
// when a JSON object was loaded and never uses ComputedSpecificity to break ties.
#endregion

#region Design
// - `--json-args` is peeled from the original args before the config filter and before user routes, including
//   after a literal `--` in a route pattern.
// - Tokens after the first `--` skip the config filter; before it, a declared long option's `--name:value` is
//   rewritten to `--name=value` so the matcher binds it.
// - Dropped configuration overrides go to `__configArgList` for ConfigurationEmitter, which must run after
//   this emitter.
// - A raw catch-all route also reads `__rawRouteArgs` (peeled args before the config filter) so `--key=value`
//   reaches its handler.
// - The reader is its own method so a call without `--json-args` never JIT-compiles it.
// - AddServeRoute offers the selected route to the forwarder with the resolved JSON object so the server
//   never reads this process's stdin or resolves `@path` from its own directory.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private enum ValueShape
  {
    Text,
    Bool,
    Number,
    Enum,
    TextList,
    NumberList,
    EnumList,
    Json
  }

  private sealed class Slot
  {
    public required string Key { get; init; }
    public required string Id { get; init; }
    public bool IsOption { get; init; }
    public bool IsFlag { get; init; }
    public bool IsList { get; init; }
    public bool IsCatchAll { get; init; }
    public bool Required { get; init; }
    public bool RequiredFlag { get; init; }
    public bool IsNullable { get; init; }
    public string? BaseConstraint { get; init; }
    public string? DeclaredType { get; init; }
    public string? VariableName { get; init; }
    public string? EnumTypeName { get; init; }
    public string? NumberClr { get; init; }
    public string? NumberKeyword { get; init; }
    public CustomConverterDefinition? CustomConverterDefinition { get; init; }
    public OptionDefinition? OptionDefinition { get; init; }
    public ParameterDefinition? ParameterDefinition { get; init; }
    public ValueShape ValueShape { get; init; }
    public string ExpectedType { get; init; } = "string";

    public bool Unresolved { get; init; }
  }

  private readonly record struct Fail(string Kind, string KeyExpression, string Message)
  {
    public string Assign(string? suffix = null)
    {
      string message = suffix is null ? Message : $"{Message} + {suffix}";
      return $"__fail ??= new global::TimeWarp.Nuru.NuruBindError(global::TimeWarp.Nuru.NuruBindErrorKind.{Kind}, {KeyExpression}, {message});";
    }
  }

  private static string KeyLiteral(string key) => $"\"{Escape(key)}\"";

  private static Fail MissingValue(Slot slot, string pattern) =>
    new("MissingValue", KeyLiteral(slot.Key), $"\"Error: Missing required value '{Escape(slot.Key)}' for '{pattern}'.\"");

  public static void EmitPrepare(StringBuilder stringBuilder, AppModel appModel, IReadOnlyList<RouteDefinition> routes)
  {
    stringBuilder.AppendLine("    // --json-args is peeled from the original args before the config filter and before user routes.");
    stringBuilder.AppendLine("    // Tokens after the first \"--\" skip the config filter. --json-args is still peeled there: a route");
    stringBuilder.AppendLine("    // whose pattern has a literal \"--\" takes --json-args after it.");
    stringBuilder.AppendLine("    string? __jsonArgsValue = null;");
    stringBuilder.AppendLine("    bool __jsonArgsSeen = false;");
    stringBuilder.AppendLine("    int __argsEndOfOptions = -1;");
    stringBuilder.AppendLine("    global::System.Collections.Generic.List<string> __jsonPeeledArgs = new(args.Length);");
    stringBuilder.AppendLine("    for (int __ji = 0; __ji < args.Length; __ji++)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string __jarg = args[__ji];");
    stringBuilder.AppendLine("      if (__argsEndOfOptions < 0 && string.Equals(__jarg, \"--\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("        __argsEndOfOptions = __jsonPeeledArgs.Count;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (__jarg.StartsWith(\"--json-args=\", global::System.StringComparison.Ordinal)");
    stringBuilder.AppendLine("        || __jarg.StartsWith(\"--json-args:\", global::System.StringComparison.Ordinal)");
    stringBuilder.AppendLine("        || __jarg.StartsWith(\"/json-args=\", global::System.StringComparison.Ordinal)");
    stringBuilder.AppendLine("        || __jarg.StartsWith(\"/json-args:\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await app.WriteBindErrorAsync(\"Error: --json-args must be a separate token. Use --json-args -, --json-args @path, or --json-args '{...}'.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("        return 1;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (string.Equals(__jarg, \"--json-args\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        if (__jsonArgsSeen)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          await app.WriteBindErrorAsync(\"Error: --json-args was specified more than once.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        __jsonArgsSeen = true;");
    stringBuilder.AppendLine("        if (__ji + 1 >= args.Length)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          await app.WriteBindErrorAsync(\"Error: --json-args requires a value.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        __jsonArgsValue = args[++__ji];");
    stringBuilder.AppendLine("        continue;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      __jsonPeeledArgs.Add(__jarg);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    EmitDeclaredOptionPredicate(stringBuilder, routes);
    stringBuilder.AppendLine("    // Returns the route token for an argument before \"--\", or null for a configuration override.");
    stringBuilder.AppendLine("    // A declared long option's --name:value is rewritten to --name=value so the matcher binds it.");
    stringBuilder.AppendLine("    static string? RouteTokenOrConfig(string arg)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      if (arg.StartsWith(\"--\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        int eqIdx = arg.IndexOf('=');");
    stringBuilder.AppendLine("        int colonIdx = arg.IndexOf(':');");
    stringBuilder.AppendLine("        if (eqIdx <= 2 && colonIdx <= 2)");
    stringBuilder.AppendLine("          return arg;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        int sepIdx = eqIdx < 0 ? colonIdx : colonIdx < 0 ? eqIdx : global::System.Math.Min(eqIdx, colonIdx);");
    stringBuilder.AppendLine("        if (!__IsDeclaredLongOption(arg.Substring(2, sepIdx - 2)))");
    stringBuilder.AppendLine("          return null;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        return arg[sepIdx] == ':' ? arg.Substring(0, sepIdx) + \"=\" + arg.Substring(sepIdx + 1) : arg;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (arg.StartsWith(\"/\", global::System.StringComparison.Ordinal) && arg.Length > 1 && char.IsLetter(arg[1]))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        int eqIdx = arg.IndexOf('=');");
    stringBuilder.AppendLine("        int colonIdx = arg.IndexOf(':');");
    stringBuilder.AppendLine("        return (eqIdx > 1) || (colonIdx > 1) ? null : arg;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      return arg;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    global::System.Collections.Generic.List<string> __routeArgList = new(__jsonPeeledArgs.Count);");
    if (appModel.HasConfiguration)
    {
      stringBuilder.AppendLine("    // Configuration reads only the overrides the route drops. A route token such as a declared");
      stringBuilder.AppendLine("    // --name:value would otherwise be read by AddCommandLine as a key that takes the next argument.");
      stringBuilder.AppendLine("    global::System.Collections.Generic.List<string> __configArgList = [];");
    }

    stringBuilder.AppendLine("    for (int __ri = 0; __ri < __jsonPeeledArgs.Count; __ri++)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string? __routeToken = __argsEndOfOptions >= 0 && __ri >= __argsEndOfOptions");
    stringBuilder.AppendLine("        ? __jsonPeeledArgs[__ri]");
    stringBuilder.AppendLine("        : RouteTokenOrConfig(__jsonPeeledArgs[__ri]);");
    stringBuilder.AppendLine("      if (__routeToken is not null)");
    stringBuilder.AppendLine("        __routeArgList.Add(__routeToken);");
    if (appModel.HasConfiguration)
    {
      stringBuilder.AppendLine("      else");
      stringBuilder.AppendLine("        __configArgList.Add(__jsonPeeledArgs[__ri]);");
    }

    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    string[] routeArgs = [.. __routeArgList];");
    bool hasRawCatchAll = false;
    foreach (RouteDefinition routeDefinition in routes)
    {
      if (routeDefinition.HasRawCatchAll)
      {
        hasRawCatchAll = true;
        break;
      }
    }

    if (hasRawCatchAll)
    {
      stringBuilder.AppendLine("    // Raw catch-all ({**args}) reads this: --json-args is peeled, configuration overrides are not.");
      stringBuilder.AppendLine("    string[] __rawRouteArgs = [.. __jsonPeeledArgs];");
    }

    stringBuilder.AppendLine("    global::System.Text.Json.JsonDocument? __jsonDoc = null;");
    stringBuilder.AppendLine("    bool __jsonBuiltInOnly = false;");
    stringBuilder.AppendLine("    if (__jsonArgsValue is not null)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      bool __jsonHelpToken = false;");
    stringBuilder.AppendLine("      for (int __hi = 0; __hi < routeArgs.Length; __hi++)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        if (routeArgs[__hi] is \"--help\" or \"-h\")");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          __jsonHelpToken = true;");
    stringBuilder.AppendLine("          break;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      __jsonBuiltInOnly = __MatchesNoBodyBuiltIn(routeArgs);");
    stringBuilder.AppendLine("      if (!__jsonBuiltInOnly && !__jsonHelpToken)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        __jsonDoc = await {ReadMethodName}(app, __jsonArgsValue, fromRepl, cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine("        if (__jsonDoc is null)");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    EmitBuiltInPredicate(stringBuilder, appModel);
  }

  private static void EmitDeclaredOptionPredicate(StringBuilder stringBuilder, IReadOnlyList<RouteDefinition> routes)
  {
    SortedSet<string> longFormsSortedSet = [with(StringComparer.Ordinal)];
    foreach (RouteDefinition routeDefinition in routes)
    {
      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        if (optionDefinition.LongForm is not null)
          longFormsSortedSet.Add(optionDefinition.LongForm);
      }
    }

    string body = longFormsSortedSet.Count == 0
      ? "false"
      : "name is " + string.Join(" or ", longFormsSortedSet.Select(form => $"\"{Escape(form)}\""));
    stringBuilder.AppendLine("    // Long options declared by this app's routes. Their =value and :value forms are not configuration.");
    stringBuilder.AppendLine($"    static bool __IsDeclaredLongOption(string name) => {body};");
    stringBuilder.AppendLine();
  }

  public static void EmitDispatch(
    StringBuilder stringBuilder,
    IReadOnlyList<RouteDefinition> routes,
    AppModel appModel,
    string methodSuffix,
    string? loggerFactoryFieldName,
    bool hasGeneratedMediator,
    bool forwardRoutes = false)
  {
    stringBuilder.AppendLine("    using (__jsonDoc)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        global::System.Collections.Generic.Dictionary<string, global::System.Text.Json.JsonElement> __jsonMap = new(global::System.StringComparer.Ordinal);");
    stringBuilder.AppendLine("        foreach (global::System.Text.Json.JsonProperty __prop in __jsonDoc.RootElement.EnumerateObject())");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          __jsonMap[__prop.Name] = __prop.Value;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        int __jsonWinner = -1;");
    stringBuilder.AppendLine("        int __jsonBestLiterals = -1;");
    stringBuilder.AppendLine("        int __jsonWinnerAttempt = 0;");
    stringBuilder.AppendLine("        global::System.Collections.Generic.List<string> __jsonTied = new();");
    stringBuilder.AppendLine("        global::System.Collections.Generic.List<global::TimeWarp.Nuru.NuruBindError> __jsonFailures = new();");

    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      RouteDefinition routeDefinition = routes[routeIndex];
      List<Slot> slots = BuildSlots(routeDefinition, routeIndex, appModel.CustomConvertersEquatableArray);
      string pattern = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern);
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"        bool __TryJson_{routeIndex}(out int literalCount, out int attempt, out bool literalsMatched, out global::TimeWarp.Nuru.NuruBindError? failure)");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine("          literalCount = 0;");
      stringBuilder.AppendLine("          attempt = 0;");
      stringBuilder.AppendLine("          literalsMatched = false;");
      stringBuilder.AppendLine("          failure = null;");
      stringBuilder.AppendLine("          bool __ok;");
      stringBuilder.AppendLine("          int __lit;");
      stringBuilder.AppendLine("          bool __litOk;");
      stringBuilder.AppendLine("          global::TimeWarp.Nuru.NuruBindError? __fail;");
      stringBuilder.AppendLine("          int __best = -1;");
      stringBuilder.AppendLine("          int __bestAttempt = 0;");
      stringBuilder.AppendLine("          bool __any = false;");
      stringBuilder.AppendLine("          bool __anyLit = false;");
      stringBuilder.AppendLine("          global::TimeWarp.Nuru.NuruBindError? __anyFail = null;");

      EmitCheckCall(stringBuilder, routeDefinition, slots, pattern, routeIndex, attempt: 0, prefix: GroupWords(routeDefinition), aliasMode: false, indent: 10);
      List<string> aliases = routeDefinition.AliasesEquatableArray.IsDefaultOrEmpty ? [] : [.. routeDefinition.AliasesEquatableArray];
      for (int aliasIndex = 0; aliasIndex < aliases.Count; aliasIndex++)
      {
        string[] aliasWords = aliases[aliasIndex].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        EmitCheckCall(stringBuilder, routeDefinition, slots, pattern, routeIndex, attempt: aliasIndex + 1, prefix: aliasWords, aliasMode: true, indent: 10);
      }

      stringBuilder.AppendLine("          if (__any)");
      stringBuilder.AppendLine("          {");
      stringBuilder.AppendLine("            literalCount = __best;");
      stringBuilder.AppendLine("            attempt = __bestAttempt;");
      stringBuilder.AppendLine("            return true;");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("          if (__anyLit)");
      stringBuilder.AppendLine("          {");
      stringBuilder.AppendLine("            literalsMatched = true;");
      stringBuilder.AppendLine("            failure = __anyFail;");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("          return false;");
      stringBuilder.AppendLine("        }");
    }

    stringBuilder.AppendLine();
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      string pattern = EmitterStringUtils.EscapeForStringLiteral(routes[routeIndex].FullPattern);
      stringBuilder.AppendLine($"        if (__TryJson_{routeIndex}(out int __jl_{routeIndex}, out int __ja_{routeIndex}, out bool __jm_{routeIndex}, out global::TimeWarp.Nuru.NuruBindError? __jf_{routeIndex}))");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          if (__jl_{routeIndex} > __jsonBestLiterals)");
      stringBuilder.AppendLine("          {");
      stringBuilder.AppendLine($"            __jsonBestLiterals = __jl_{routeIndex};");
      stringBuilder.AppendLine($"            __jsonWinner = {routeIndex};");
      stringBuilder.AppendLine($"            __jsonWinnerAttempt = __ja_{routeIndex};");
      stringBuilder.AppendLine("            __jsonTied.Clear();");
      stringBuilder.AppendLine($"            __jsonTied.Add(\"{pattern}\");");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine($"          else if (__jl_{routeIndex} == __jsonBestLiterals)");
      stringBuilder.AppendLine("          {");
      stringBuilder.AppendLine($"            __jsonTied.Add(\"{pattern}\");");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine($"        else if (__jm_{routeIndex} && __jf_{routeIndex} is not null)");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine($"          __jsonFailures.Add(__jf_{routeIndex});");
      stringBuilder.AppendLine("        }");
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        if (__jsonTied.Count > 1)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          __jsonTied.Sort(global::System.StringComparer.Ordinal);");
    stringBuilder.AppendLine("          string __tieList = string.Join(\", \", __jsonTied.Select(static __p => \"'\" + __p + \"'\"));");
    stringBuilder.AppendLine("          await app.WriteBindErrorAsync(\"Error: --json-args matches more than one route: \" + __tieList + \".\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("        if (__jsonWinner < 0)");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine("          if (__jsonFailures.Count > 0)");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            await app.WriteBindErrorAsync(__jsonFailures[0]).ConfigureAwait(false);");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine("          else");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine("            await app.Terminal.WriteErrorLineAsync(\"Unknown command. Use --help for usage.\").ConfigureAwait(false);");
    stringBuilder.AppendLine("          }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("          return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine();
    if (forwardRoutes)
    {
      stringBuilder.AppendLine("        string?[] __forwardRoutes =");
      stringBuilder.AppendLine("        [");
      foreach (RouteDefinition routeDefinition in routes)
      {
        stringBuilder.AppendLine(routeDefinition.IsLocalOnly
          ? "          null,"
          : $"          \"{EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern)}\",");
      }

      stringBuilder.AppendLine("        ];");
      stringBuilder.AppendLine("        if (!fromRepl && __forwardRoutes[__jsonWinner] is string __forwardRoute");
      stringBuilder.AppendLine("          && await global::TimeWarp.Nuru.NuruForwarding.TryForwardAsync(app, __forwardRoute, args, __jsonDoc.RootElement.GetRawText(), __forwardMode, cancellationToken).ConfigureAwait(false) is int __jsonForwardedExit)");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine("          return __jsonForwardedExit;");
      stringBuilder.AppendLine("        }");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine("        switch (__jsonWinner)");
    stringBuilder.AppendLine("        {");
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      EmitBindCase(stringBuilder, routes[routeIndex], routeIndex, appModel, methodSuffix, loggerFactoryFieldName, hasGeneratedMediator);
    }

    stringBuilder.AppendLine("          default:");
    stringBuilder.AppendLine("            await app.Terminal.WriteErrorLineAsync(\"Unknown command. Use --help for usage.\").ConfigureAwait(false);");
    stringBuilder.AppendLine("            return 1;");
    stringBuilder.AppendLine("        }");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }
}
