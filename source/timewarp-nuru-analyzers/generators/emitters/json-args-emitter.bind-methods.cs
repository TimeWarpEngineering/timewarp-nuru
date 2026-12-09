#region Purpose
// Emits the JSON bound classes, bind methods, and TryBind dispatcher.
#endregion

#region Design
// - `--json-args` and `NuruApp.TryBind` call the same per-route bind method, so they share one binder.
// - `TryBind` names the route by pattern and passes argv holding only its literal words; every parameter and
//   option comes from the JSON object.
// - The invoke body for a bound request is its own generated method, set up after configuration, services and
//   command scope; every path returns or throws.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static void EmitCheckCall(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    List<Slot> slots,
    string pattern,
    int routeIndex,
    int attempt,
    IReadOnlyList<string> prefix,
    bool aliasMode,
    int indent)
  {
    string ind = new(' ', indent);
    stringBuilder.AppendLine($"{ind}__ok = true;");
    stringBuilder.AppendLine($"{ind}__lit = 0;");
    stringBuilder.AppendLine($"{ind}__litOk = true;");
    stringBuilder.AppendLine($"{ind}__fail = null;");
    stringBuilder.AppendLine($"{ind}{{");
    EmitAttemptBody(stringBuilder, routeDefinition, slots, pattern, prefix, aliasMode, bind: false, indent + 2);
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}if (__ok && __litOk)");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  if (__lit > __best)");
    stringBuilder.AppendLine($"{ind}  {{");
    stringBuilder.AppendLine($"{ind}    __best = __lit;");
    stringBuilder.AppendLine($"{ind}    __bestAttempt = {attempt};");
    stringBuilder.AppendLine($"{ind}    __any = true;");
    stringBuilder.AppendLine($"{ind}  }}");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine($"{ind}else if (__litOk)");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __anyLit = true;");
    stringBuilder.AppendLine($"{ind}  __anyFail ??= __fail;");
    stringBuilder.AppendLine($"{ind}}}");
    _ = routeIndex;
  }

  private static void EmitBindCase(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    AppModel appModel,
    string methodSuffix,
    string? loggerFactoryFieldName,
    bool hasGeneratedMediator)
  {
    string bound = BoundClassName(methodSuffix, routeIndex);
    stringBuilder.AppendLine($"          case {routeIndex}:");
    stringBuilder.AppendLine("          {");
    stringBuilder.AppendLine($"            if (!{BindMethodName(methodSuffix, routeIndex)}(routeArgs, __jsonMap, __jsonWinnerAttempt, out {bound}? __bound, out global::TimeWarp.Nuru.NuruBindError? __bindFail) || __bound is null)");
    stringBuilder.AppendLine("            {");
    stringBuilder.AppendLine("              await (__bindFail is not null ? app.WriteBindErrorAsync(__bindFail) : app.Terminal.WriteErrorLineAsync(\"Unknown command. Use --help for usage.\")).ConfigureAwait(false);");
    stringBuilder.AppendLine("              return 1;");
    stringBuilder.AppendLine("            }");
    stringBuilder.AppendLine();
    EmitUnpackAndInvoke(stringBuilder, routeDefinition, routeIndex, appModel, methodSuffix, loggerFactoryFieldName, hasGeneratedMediator, "__bound", captureResultInto: null, indent: 12);
    stringBuilder.AppendLine("            return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
    stringBuilder.AppendLine("          }");
  }

  private static void EmitUnpackAndInvoke(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    AppModel appModel,
    string methodSuffix,
    string? loggerFactoryFieldName,
    bool hasGeneratedMediator,
    string boundVariable,
    string? captureResultInto,
    int indent)
  {
    string ind = new(' ', indent);
    List<Slot> slots = BuildSlots(routeDefinition, routeIndex, appModel.CustomConvertersEquatableArray);
    foreach (Slot slot in slots)
    {
      if (slot.VariableName is not null)
        stringBuilder.AppendLine($"{ind}{slot.DeclaredType ?? "string"} {slot.VariableName} = {boundVariable}.{slot.VariableName};");
    }

    foreach (Slot slot in slots)
    {
      if (slot.OptionDefinition is not null && NeedsJsonSuppliedFlag(routeDefinition, slot.OptionDefinition))
        stringBuilder.AppendLine($"{ind}bool __supplied_{slot.Id} = {boundVariable}.__supplied_{slot.Id};");
    }

    InterceptorEmitter.EmitMissingHandlerOnDispatch(
      stringBuilder,
      routeDefinition,
      appModel.UseMicrosoftDependencyInjection,
      hasGeneratedMediator,
      ind);
    InterceptorEmitter.EmitExclusiveGate(stringBuilder, routeDefinition, ind);
    EmitInvoke(stringBuilder, routeDefinition, routeIndex, appModel, methodSuffix, loggerFactoryFieldName, hasGeneratedMediator, indent, captureResultInto);
  }

  public static void EmitInvocationDispatch(
    StringBuilder stringBuilder,
    IReadOnlyList<RouteDefinition> routes,
    AppModel appModel,
    string methodSuffix,
    string? loggerFactoryFieldName,
    bool hasGeneratedMediator)
  {
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      switch (__invocation.NuruBoundRequest)");
    stringBuilder.AppendLine("      {");
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      RouteDefinition routeDefinition = routes[routeIndex];
      stringBuilder.AppendLine($"        case {BoundClassName(methodSuffix, routeIndex)} __bound:");
      stringBuilder.AppendLine("        {");
      stringBuilder.AppendLine("          if (__invocation.RenderTerminal is not null)");
      stringBuilder.AppendLine("          {");
      HandlerInvokerEmitter.EmitRender(
        stringBuilder,
        routeDefinition,
        "__invocation.Result",
        "__invocation.RenderTerminal",
        appModel.ServicesEquatableArray,
        appModel.HttpClientConfigurationsEquatableArray,
        loggerFactoryFieldName,
        appModel.UseMicrosoftDependencyInjection,
        methodSuffix,
        "            ",
        appModel.VerbatimRendererOutput);
      stringBuilder.AppendLine("            return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("          {");
      EmitUnpackAndInvoke(stringBuilder, routeDefinition, routeIndex, appModel, methodSuffix, loggerFactoryFieldName, hasGeneratedMediator, "__bound", captureResultInto: "__invocation.Result", indent: 12);
      stringBuilder.AppendLine("            __invocation.Dispatched = true;");
      stringBuilder.AppendLine("            return global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode;");
      stringBuilder.AppendLine("          }");
      stringBuilder.AppendLine("        }");
    }

    stringBuilder.AppendLine("        default:");
    stringBuilder.AppendLine("          throw new global::System.ArgumentException(\"The request was not bound by this NuruApp.\", \"request\");");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }

  public static void EmitBindMethods(StringBuilder stringBuilder, IReadOnlyList<RouteDefinition> routes, AppModel appModel, string methodSuffix)
  {
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      EmitBoundClass(stringBuilder, routes[routeIndex], routeIndex, appModel, methodSuffix);
      EmitBindMethod(stringBuilder, routes[routeIndex], routeIndex, appModel, methodSuffix);
    }

    EmitTryBind(stringBuilder, routes, methodSuffix);
  }

  private static string BoundClassName(string methodSuffix, int routeIndex) => $"__JsonBound{methodSuffix}_{routeIndex}";

  private static string BindMethodName(string methodSuffix, int routeIndex) => $"__JsonBind{methodSuffix}_{routeIndex}";

  internal static string TryBindMethodName(string methodSuffix) => $"__TryBindJson{methodSuffix}";

  private static void EmitBoundClass(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, AppModel appModel, string methodSuffix)
  {
    List<Slot> slots = BuildSlots(routeDefinition, routeIndex, appModel.CustomConvertersEquatableArray);
    string name = BoundClassName(methodSuffix, routeIndex);
    string pattern = Escape(routeDefinition.FullPattern);
    stringBuilder.AppendLine($"  private sealed class {name} : global::TimeWarp.Nuru.NuruBoundRequest");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    public {name}() : base(\"{pattern}\") {{ }}");
    foreach (Slot slot in slots)
    {
      if (slot.VariableName is not null)
        stringBuilder.AppendLine($"    public {slot.DeclaredType ?? "string"} {slot.VariableName} = default!;");
    }

    foreach (Slot slot in slots)
    {
      if (slot.OptionDefinition is not null && NeedsJsonSuppliedFlag(routeDefinition, slot.OptionDefinition))
        stringBuilder.AppendLine($"    public bool __supplied_{slot.Id};");
    }

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitBindMethod(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, AppModel appModel, string methodSuffix)
  {
    List<Slot> slots = BuildSlots(routeDefinition, routeIndex, appModel.CustomConvertersEquatableArray);
    string pattern = Escape(routeDefinition.FullPattern);
    string bound = BoundClassName(methodSuffix, routeIndex);
    List<string> aliases = routeDefinition.AliasesEquatableArray.IsDefaultOrEmpty ? [] : [.. routeDefinition.AliasesEquatableArray];
    stringBuilder.AppendLine($"  private static bool {BindMethodName(methodSuffix, routeIndex)}(");
    stringBuilder.AppendLine("    string[] routeArgs,");
    stringBuilder.AppendLine("    global::System.Collections.Generic.Dictionary<string, global::System.Text.Json.JsonElement> __jsonMap,");
    stringBuilder.AppendLine("    int __jsonWinnerAttempt,");
    stringBuilder.AppendLine($"    out {bound}? __boundOut,");
    stringBuilder.AppendLine("    out global::TimeWarp.Nuru.NuruBindError? __failOut)");
    stringBuilder.AppendLine("  {");
    foreach (Slot slot in slots)
    {
      if (slot.VariableName is null)
        continue;

      string type = slot.DeclaredType ?? "string";
      if (slot.IsList)
      {
        stringBuilder.AppendLine($"    {type} {slot.VariableName} = [];");
      }
      else if (slot.IsFlag)
      {
        stringBuilder.AppendLine($"    {type} {slot.VariableName} = false;");
      }
      else
      {
        stringBuilder.AppendLine($"    {type} {slot.VariableName} = {DefaultInitializer(slot)};");
      }
    }

    foreach (Slot slot in slots)
    {
      if (slot.OptionDefinition is not null && NeedsJsonSuppliedFlag(routeDefinition, slot.OptionDefinition))
        stringBuilder.AppendLine($"    bool __supplied_{slot.Id} = false;");
    }

    stringBuilder.AppendLine("    bool __ok;");
    stringBuilder.AppendLine("    int __lit;");
    stringBuilder.AppendLine("    bool __litOk;");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.NuruBindError? __fail;");
    stringBuilder.AppendLine("    if (__jsonWinnerAttempt == 0)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __ok = true; __lit = 0; __litOk = true; __fail = null;");
    EmitAttemptBody(stringBuilder, routeDefinition, slots, pattern, GroupWords(routeDefinition), aliasMode: false, bind: true, indent: 6);
    stringBuilder.AppendLine("    }");
    for (int aliasIndex = 0; aliasIndex < aliases.Count; aliasIndex++)
    {
      string[] aliasWords = aliases[aliasIndex].Split(' ', StringSplitOptions.RemoveEmptyEntries);
      stringBuilder.AppendLine($"    else if (__jsonWinnerAttempt == {aliasIndex + 1})");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine("      __ok = true; __lit = 0; __litOk = true; __fail = null;");
      EmitAttemptBody(stringBuilder, routeDefinition, slots, pattern, aliasWords, aliasMode: true, bind: true, indent: 6);
      stringBuilder.AppendLine("    }");
    }

    stringBuilder.AppendLine("    else");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __ok = false; __lit = 0; __litOk = false; __fail = null;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    _ = __lit;");
    stringBuilder.AppendLine("    _ = __litOk;");
    stringBuilder.AppendLine("    if (!__ok)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __boundOut = null;");
    stringBuilder.AppendLine("      __failOut = __fail ?? new global::TimeWarp.Nuru.NuruBindError(global::TimeWarp.Nuru.NuruBindErrorKind.UnknownRoute, null, \"Unknown command. Use --help for usage.\");");
    stringBuilder.AppendLine("      return false;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"    __boundOut = new {bound}");
    stringBuilder.AppendLine("    {");
    foreach (Slot slot in slots)
    {
      if (slot.VariableName is not null)
        stringBuilder.AppendLine($"      {slot.VariableName} = {slot.VariableName},");
    }

    foreach (Slot slot in slots)
    {
      if (slot.OptionDefinition is not null && NeedsJsonSuppliedFlag(routeDefinition, slot.OptionDefinition))
        stringBuilder.AppendLine($"      __supplied_{slot.Id} = __supplied_{slot.Id},");
    }

    stringBuilder.AppendLine("    };");
    stringBuilder.AppendLine("    __failOut = null;");
    stringBuilder.AppendLine("    return true;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitTryBind(StringBuilder stringBuilder, IReadOnlyList<RouteDefinition> routes, string methodSuffix)
  {
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      string words = string.Join(", ", LiteralWords(routes[routeIndex]).Select(w => $"\"{Escape(w)}\""));
      stringBuilder.AppendLine($"  private static readonly string[] __JsonRouteWords{methodSuffix}_{routeIndex} = [{words}];");
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static bool {TryBindMethodName(methodSuffix)}(");
    stringBuilder.AppendLine("    string route,");
    stringBuilder.AppendLine("    global::System.Text.Json.JsonElement arguments,");
    stringBuilder.AppendLine("    out global::TimeWarp.Nuru.NuruBoundRequest? request,");
    stringBuilder.AppendLine("    out global::TimeWarp.Nuru.NuruBindError? error)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    request = null;");
    stringBuilder.AppendLine("    global::System.Collections.Generic.Dictionary<string, global::System.Text.Json.JsonElement> __jsonMap = new(global::System.StringComparer.Ordinal);");
    stringBuilder.AppendLine("    if (arguments.ValueKind == global::System.Text.Json.JsonValueKind.Object)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      foreach (global::System.Text.Json.JsonProperty __prop in arguments.EnumerateObject())");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        __jsonMap[__prop.Name] = __prop.Value;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    else if (arguments.ValueKind != global::System.Text.Json.JsonValueKind.Undefined)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      error = new global::TimeWarp.Nuru.NuruBindError(global::TimeWarp.Nuru.NuruBindErrorKind.NotAnObject, null, \"Error: arguments must be a JSON object.\");");
    stringBuilder.AppendLine("      return false;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    for (int routeIndex = 0; routeIndex < routes.Count; routeIndex++)
    {
      string pattern = Escape(routes[routeIndex].FullPattern);
      stringBuilder.AppendLine($"    if (string.Equals(route, \"{pattern}\", global::System.StringComparison.Ordinal))");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine($"      bool __bound = {BindMethodName(methodSuffix, routeIndex)}(__JsonRouteWords{methodSuffix}_{routeIndex}, __jsonMap, 0, out {BoundClassName(methodSuffix, routeIndex)}? __request, out error);");
      stringBuilder.AppendLine("      request = __request;");
      stringBuilder.AppendLine("      return __bound;");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine();
    }

    stringBuilder.AppendLine("    error = new global::TimeWarp.Nuru.NuruBindError(global::TimeWarp.Nuru.NuruBindErrorKind.UnknownRoute, null, \"Error: Unknown route '\" + route + \"'.\");");
    stringBuilder.AppendLine("    return false;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }
}
