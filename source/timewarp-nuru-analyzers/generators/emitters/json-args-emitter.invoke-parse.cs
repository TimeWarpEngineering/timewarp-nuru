#region Purpose
// Emits JSON invoke, parse preamble, and built-in predicate code.
#endregion

#region Design
// - The `--json-args` reader is a separate generated method, not inline in ExecuteRouteAsync, so a run
//   without `--json-args` does not JIT-compile it.
// - ExecuteRouteAsync still names `JsonDocument`, so System.Text.Json can still load on that run.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class JsonArgsEmitter
{
  private static void EmitInvoke(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    AppModel appModel,
    string methodSuffix,
    string? loggerFactoryFieldName,
    bool hasGeneratedMediator,
    int indent,
    string? captureResultInto)
  {
    string ind = new(' ', indent);
    ImmutableArray<BehaviorDefinition> behaviors = appModel.BehaviorsEquatableArray.IsDefault ? [] : appModel.BehaviorsEquatableArray;
    ImmutableArray<CustomConverterDefinition> converters = appModel.CustomConvertersEquatableArray.IsDefault ? [] : appModel.CustomConvertersEquatableArray;
    _ = converters;
    if (behaviors.Length > 0)
    {
      bool commandCreatedByBehavior = routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command;
      BehaviorEmitter.EmitPipelineWrapper(
        stringBuilder,
        routeDefinition,
        routeIndex,
        behaviors,
        appModel.ServicesEquatableArray,
        indent,
        () => HandlerInvokerEmitter.Emit(
          stringBuilder,
          routeDefinition,
          routeIndex,
          appModel.ServicesEquatableArray,
          indent + 2,
          commandAlreadyCreated: commandCreatedByBehavior,
          loggerFactoryFieldName: loggerFactoryFieldName,
          useRuntimeDI: appModel.UseMicrosoftDependencyInjection,
          runtimeDISuffix: methodSuffix,
          httpClientConfigurations: appModel.HttpClientConfigurationsEquatableArray,
          useDirectInvoke: appModel.UseDirectInvoke,
          hasGeneratedMediator: hasGeneratedMediator,
          jsonArgsPath: true,
          captureResultInto: captureResultInto,
          verbatimRendererOutput: appModel.VerbatimRendererOutput),
        methodSuffix: methodSuffix,
        jsonArgsPath: true);
    }
    else
    {
      HandlerInvokerEmitter.Emit(
        stringBuilder,
        routeDefinition,
        routeIndex,
        appModel.ServicesEquatableArray,
        indent,
        loggerFactoryFieldName: loggerFactoryFieldName,
        useRuntimeDI: appModel.UseMicrosoftDependencyInjection,
        runtimeDISuffix: methodSuffix,
        httpClientConfigurations: appModel.HttpClientConfigurationsEquatableArray,
        useDirectInvoke: appModel.UseDirectInvoke,
        hasGeneratedMediator: hasGeneratedMediator,
        jsonArgsPath: true,
        captureResultInto: captureResultInto,
        verbatimRendererOutput: appModel.VerbatimRendererOutput);
    }

    _ = ind;
  }

  public const string ReadMethodName = "__ReadJsonArgsAsync";

  public static void EmitReadMethod(StringBuilder stringBuilder)
  {
    stringBuilder.AppendLine($"  private static async global::System.Threading.Tasks.Task<global::System.Text.Json.JsonDocument?> {ReadMethodName}(NuruApp app, string __jsonArgsValue, bool fromRepl, global::System.Threading.CancellationToken cancellationToken)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (fromRepl && __jsonArgsValue == \"-\")");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await app.WriteBindErrorAsync(\"Error: --json-args - is not available in the REPL. Use @path or a single-line '{\\\"…\\\"}'.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return null;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    string __jsonText;");
    stringBuilder.AppendLine("    if (__jsonArgsValue == \"-\")");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      if (!global::System.Console.IsInputRedirected)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await app.WriteBindErrorAsync(\"Error: --json-args - requires redirected stdin.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("        return null;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      using global::System.IO.StreamReader __jsonReader = new(global::System.Console.OpenStandardInput(), global::System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);");
    stringBuilder.AppendLine("      __jsonText = await __jsonReader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);");
    stringBuilder.AppendLine("      if (string.IsNullOrWhiteSpace(__jsonText))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await app.WriteBindErrorAsync(\"Error: --json-args - got empty stdin.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("        return null;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    else if (__jsonArgsValue.StartsWith(\"@\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      string __jsonPath = __jsonArgsValue.Substring(1);");
    stringBuilder.AppendLine("      if (__jsonPath.Contains(\"://\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await app.WriteBindErrorAsync(\"Error: --json-args @path does not accept URIs.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("        return null;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      if (__jsonPath == \"~\" || __jsonPath.StartsWith(\"~/\", global::System.StringComparison.Ordinal) || __jsonPath.StartsWith(\"~\\\\\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        string __home = global::System.Environment.GetFolderPath(global::System.Environment.SpecialFolder.UserProfile);");
    stringBuilder.AppendLine("        __jsonPath = __jsonPath == \"~\" ? __home : global::System.IO.Path.Combine(__home, __jsonPath.Substring(2));");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("      try");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        __jsonText = global::System.IO.File.ReadAllText(global::TimeWarp.Nuru.NuruCallContext.GetFullPath(__jsonPath), global::System.Text.Encoding.UTF8);");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("      catch (global::System.Exception)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        await app.WriteBindErrorAsync(\"Error: --json-args could not read '\" + __jsonPath + \"'.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("        return null;");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    else if (__jsonArgsValue.StartsWith(\"{\", global::System.StringComparison.Ordinal))");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __jsonText = __jsonArgsValue;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    else");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await app.WriteBindErrorAsync(\"Error: --json-args value must be -, @path, or a JSON object.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return null;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    global::System.Text.Json.JsonDocument __jsonDoc;");
    stringBuilder.AppendLine("    try");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __jsonDoc = global::System.Text.Json.JsonDocument.Parse(__jsonText);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    catch (global::System.Text.Json.JsonException)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await app.WriteBindErrorAsync(\"Error: --json-args value is not valid JSON.\", null, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return null;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (__jsonDoc.RootElement.ValueKind != global::System.Text.Json.JsonValueKind.Object)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      __jsonDoc.Dispose();");
    stringBuilder.AppendLine("      await app.WriteBindErrorAsync(\"Error: --json-args value must be a JSON object.\", global::TimeWarp.Nuru.NuruBindErrorKind.NotAnObject, null).ConfigureAwait(false);");
    stringBuilder.AppendLine("      return null;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    return __jsonDoc;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitBuiltInPredicate(StringBuilder stringBuilder, AppModel appModel)
  {
    stringBuilder.AppendLine("    static bool __MatchesNoBodyBuiltIn(string[] routeArgs)");
    stringBuilder.AppendLine("    {");
    if (appModel.HasHelp)
    {
      stringBuilder.AppendLine("      if (routeArgs is [\"--help\" or \"-h\"]) return true;");
    }

    stringBuilder.AppendLine("      if (routeArgs is [\"--version\"]) return true;");
    stringBuilder.AppendLine("      if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\") && (routeArgs[3] == \"--group-filter\" || routeArgs[3] == \"-g\")) return true;");
    stringBuilder.AppendLine("      if (routeArgs.Length == 5 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\") && (routeArgs[3] == \"--search\" || routeArgs[3] == \"-s\")) return true;");
    stringBuilder.AppendLine("      if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--search\" || routeArgs[1] == \"-s\")) return true;");
    stringBuilder.AppendLine("      if (routeArgs.Length == 3 && routeArgs[0] == \"--capabilities\" && (routeArgs[1] == \"--group-filter\" || routeArgs[1] == \"-g\")) return true;");
    stringBuilder.AppendLine("      if (routeArgs is [\"--capabilities\"]) return true;");
    if (appModel.HasCheckUpdatesRoute)
    {
      stringBuilder.AppendLine("      if (routeArgs is [\"--check-updates\"]) return true;");
    }

    if (appModel.McpRouteModel is not null)
    {
      stringBuilder.AppendLine($"      if (routeArgs is [\"{BuiltInFlags.McpRouteForm}\"]) return true;");
    }

    if (appModel.ServeRouteModel is not null)
    {
      stringBuilder.AppendLine($"      if (routeArgs is [\"{BuiltInFlags.ServeRouteForm}\"] or [\"{BuiltInFlags.ServeRouteForm}\", \"--status\" or \"--stop\"]) return true;");
    }

    if (appModel.HasCompletion)
    {
      stringBuilder.AppendLine("      if (routeArgs.Length >= 2 && routeArgs[0] == \"__complete\" && int.TryParse(routeArgs[1], out _)) return true;");
      stringBuilder.AppendLine("      if (routeArgs is [\"--generate-completion\", _]) return true;");
      stringBuilder.AppendLine("      if (routeArgs is [\"--install-completion\", \"--dry-run\"]) return true;");
      stringBuilder.AppendLine("      if (routeArgs is [\"--install-completion\", \"--dry-run\", _]) return true;");
      stringBuilder.AppendLine("      if (routeArgs is [\"--install-completion\"]) return true;");
      stringBuilder.AppendLine("      if (routeArgs is [\"--install-completion\", _]) return true;");
    }

    stringBuilder.AppendLine("      return false;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
  }
}
