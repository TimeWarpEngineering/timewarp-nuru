#region Purpose
// Emits the cached GetCapabilities builder and the PrintCapabilities method that serialize the app's
// capabilities DTO for AI agent discovery (--capabilities).
#endregion

#region Design
// NuruApp.Capabilities exposes the same instance in process. The output is a flat list of
// EndpointCapability objects with GroupPath arrays; group descriptions go in Groups (CapabilitiesGroupsEmitter).
#endregion

namespace TimeWarp.Nuru.Generators;

/// <summary>
/// Emits code to build and serialize a CapabilitiesResponse DTO for AI agents.
/// Creates the cached GetCapabilities method that builds the catalog once and the PrintCapabilities
/// method that writes it as JSON.
/// All routes are emitted as a flat list; group hierarchy is encoded in the GroupPath array.
/// </summary>
internal static class CapabilitiesEmitter
{
  /// <summary>
  /// Emits the GetCapabilities, BuildCapabilities and PrintCapabilities methods for an application.
  /// </summary>
  /// <param name="sb">The StringBuilder to append to.</param>
  /// <param name="model">The application model containing routes and metadata.</param>
  /// <param name="methodSuffix">Suffix for method name (e.g., "_0" for multi-app assemblies).</param>
  /// <param name="enumValues">Precomputed enum member names keyed by normalized metadata type name.</param>
  public static void Emit(StringBuilder sb, AppModel model, string methodSuffix, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    sb.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse? __capabilities{methodSuffix};");
    sb.AppendLine();
    sb.AppendLine("  // Built on first use and cached. NuruApp.Capabilities and --capabilities share this instance.");
    sb.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse GetCapabilities{methodSuffix}() =>");
    sb.AppendLine($"    global::System.Threading.LazyInitializer.EnsureInitialized(ref __capabilities{methodSuffix}, BuildCapabilities{methodSuffix});");
    sb.AppendLine();
    sb.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse BuildCapabilities{methodSuffix}()");
    sb.AppendLine("  {");

    EmitResponseConstruction(sb, model, enumValues);

    sb.AppendLine("    return response;");
    sb.AppendLine("  }");
    sb.AppendLine();
    sb.AppendLine($"  private static void PrintCapabilities{methodSuffix}(ITerminal terminal, string? groupFilter = null)");
    sb.AppendLine("  {");
    sb.AppendLine($"    global::TimeWarp.Nuru.CapabilitiesResponse response = groupFilter is null ? GetCapabilities{methodSuffix}() : GetCapabilities{methodSuffix}().FilterByGroup(groupFilter);");
    sb.AppendLine("    string json = global::System.Text.Json.JsonSerializer.Serialize(response, global::TimeWarp.Nuru.CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);");
    sb.AppendLine("    terminal.WriteLine(json);");
    sb.AppendLine("  }");

    EmitSearchCapabilities(sb, model, methodSuffix);
  }

  /// <summary>
  /// Emits the SearchCapabilitiesAsync method for calling nuru subprocess.
  /// </summary>
  /// <param name="sb">The StringBuilder to append to.</param>
  /// <param name="model">The application model containing name and version.</param>
  /// <param name="methodSuffix">Suffix for method name (e.g., "_0" for multi-app assemblies).</param>
  private static void EmitSearchCapabilities(StringBuilder sb, AppModel model, string methodSuffix)
  {
    string? nameLiteral = model.Name is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(model.Name)}\"" : null;

    sb.AppendLine();
    sb.AppendLine($"  private static async global::System.Threading.Tasks.Task<int> SearchCapabilitiesAsync{methodSuffix}(ITerminal terminal, string query, string? groupFilter = null)");
    sb.AppendLine("  {");
    sb.AppendLine("    // Build nuru arguments");
    sb.AppendLine("    global::System.Collections.Generic.List<string> args = new()");
    sb.AppendLine("    {");
    sb.AppendLine("      \"search\",");
    sb.AppendLine($"      \"--cli\", {nameLiteral ?? "global::System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name!"},");
    sb.AppendLine("    };");
    sb.AppendLine();
    sb.AppendLine("    if (groupFilter is not null)");
    sb.AppendLine("    {");
    sb.AppendLine("      args.Add(\"--group\");");
    sb.AppendLine("      args.Add(groupFilter);");
    sb.AppendLine("    }");
    sb.AppendLine();
    sb.AppendLine("    args.Add(\"--query\");");
    sb.AppendLine("    args.Add(query);");
    sb.AppendLine();
    sb.AppendLine("    // Execute nuru via Amuru (wrap in try-catch for missing tool)");
    sb.AppendLine("    global::TimeWarp.Amuru.CommandOutput output;");
    sb.AppendLine("    try");
    sb.AppendLine("    {");
    sb.AppendLine("      output = await global::TimeWarp.Amuru.Shell.Builder(\"nuru\")");
    sb.AppendLine("        .WithArguments([.. args])");
    sb.AppendLine("        .WithNoValidation()");
    sb.AppendLine("        .CaptureAsync().ConfigureAwait(false);");
    sb.AppendLine("    }");
    sb.AppendLine("    catch (global::System.ComponentModel.Win32Exception)");
    sb.AppendLine("    {");
    sb.AppendLine("      // nuru not found - show install instructions");
    sb.AppendLine("      await terminal.WriteErrorLineAsync(\"Search requires TimeWarp.Nuru.Search to be installed.\").ConfigureAwait(false);");
    sb.AppendLine("      await terminal.WriteErrorLineAsync(\"Install with: dotnet tool install --global TimeWarp.Nuru.Search\").ConfigureAwait(false);");
    sb.AppendLine("      return 1;");
    sb.AppendLine("    }");
    sb.AppendLine();
    sb.AppendLine("    if (!output.Success)");
    sb.AppendLine("    {");
    sb.AppendLine("      await terminal.WriteErrorLineAsync(\"Search requires TimeWarp.Nuru.Search to be installed.\").ConfigureAwait(false);");
    sb.AppendLine("      await terminal.WriteErrorLineAsync(\"Install with: dotnet tool install --global TimeWarp.Nuru.Search\").ConfigureAwait(false);");
    sb.AppendLine("      return 1;");
    sb.AppendLine("    }");
    sb.AppendLine();
    sb.AppendLine("    await terminal.WriteLineAsync(output.Stdout).ConfigureAwait(false);");
    sb.AppendLine("    return 0;");
    sb.AppendLine("  }");
  }

  /// <summary>
  /// Emits the CapabilitiesResponse object construction code.
  /// </summary>
  private static void EmitResponseConstruction(StringBuilder sb, AppModel model, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    string? nameLiteral = model.Name is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(model.Name)}\"" : null;
    string version = EmitterStringUtils.EscapeForStringLiteral(model.Version ?? "0.0.0");

    sb.AppendLine("    global::System.Collections.Generic.List<global::TimeWarp.Nuru.EndpointCapability> __endpoints = new();");
    sb.AppendLine();

    ImmutableArray<RouteDefinition> routes = model.Routes;
    for (int i = 0; i < routes.Length; i++)
    {
      RouteDefinition route = routes[i];
      EmitEndpointCapabilityAdd(sb, route, enumValues);
    }

    sb.AppendLine();
    sb.AppendLine("    global::TimeWarp.Nuru.CapabilitiesResponse response = new()");
    sb.AppendLine("    {");
    sb.AppendLine($"      Name = {nameLiteral ?? "global::System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name!"},");
    sb.AppendLine($"      Version = \"{version}\",");

    if (model.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(model.Description);
      sb.AppendLine($"      Description = \"{description}\",");
    }

    sb.AppendLine("      Endpoints = __endpoints.AsReadOnly(),");
    CapabilitiesGroupsEmitter.Emit(sb, routes);
    sb.AppendLine("      Invocation = global::TimeWarp.Nuru.InvocationCapability.Standard");
    sb.AppendLine("    };");
  }

  /// <summary>
  /// Emits code to add a single EndpointCapability to the endpoints list.
  /// </summary>
  private static void EmitEndpointCapabilityAdd(StringBuilder sb, RouteDefinition route, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    string pattern = EmitterStringUtils.EscapeForStringLiteral(route.FullPattern);
    IReadOnlyList<string> groupPathParts = route.CatalogGroupPath;
    string kindValue = MapMessageTypeToKind(route.MessageType);

    sb.AppendLine("    __endpoints.Add(");
    sb.AppendLine("      new global::TimeWarp.Nuru.EndpointCapability");
    sb.AppendLine("      {");
    sb.AppendLine($"        Pattern = \"{pattern}\",");

    // GroupPath
    sb.Append("        GroupPath = [");
    for (int i = 0; i < groupPathParts.Count; i++)
    {
      if (i > 0)
        sb.Append(", ");
      sb.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(groupPathParts[i])}\"");
    }

    sb.AppendLine("],");

    // Aliases
    sb.Append("        Aliases = [");
    IReadOnlyList<string> aliases = [.. route.Aliases];
    for (int i = 0; i < aliases.Count; i++)
    {
      if (i > 0)
        sb.Append(", ");
      sb.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(aliases[i])}\"");
    }

    sb.AppendLine("],");

    // Description
    if (route.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(route.Description);
      sb.AppendLine($"        Description = \"{description}\",");
    }

    // Kind
    sb.AppendLine($"        Kind = global::TimeWarp.Nuru.EndpointKind.{kindValue},");

    // Parameters
    sb.AppendLine("        Parameters =");
    sb.AppendLine("        [");
    IReadOnlyList<ParameterDefinition> parameters = [.. route.Parameters];
    for (int i = 0; i < parameters.Count; i++)
    {
      ParameterDefinition param = parameters[i];
      bool paramIsLast = i == parameters.Count - 1;
      string? handlerTypeName = route.Handler.Parameters
        .FirstOrDefault(p => p.Source == BindingSource.Parameter &&
          string.Equals(p.SourceName, param.Name, StringComparison.OrdinalIgnoreCase))
        ?.ParameterTypeName;
      EmitParameterCapability(sb, param, paramIsLast, enumValues, handlerTypeName);
    }

    sb.AppendLine("        ],");

    // Options
    sb.AppendLine("        Options =");
    sb.AppendLine("        [");
    IReadOnlyList<OptionDefinition> options = [.. route.Options];
    for (int i = 0; i < options.Count; i++)
    {
      OptionDefinition option = options[i];
      bool optionIsLast = i == options.Count - 1;
      string? handlerTypeName = route.Handler.Parameters
        .FirstOrDefault(p => p.Source == BindingSource.Option &&
          string.Equals(p.SourceName, option.LongForm ?? option.ShortForm, StringComparison.OrdinalIgnoreCase))
        ?.ParameterTypeName;
      EmitOptionCapability(sb, option, optionIsLast, enumValues, handlerTypeName);
    }

    sb.AppendLine("        ],");

    // Examples (omitted entirely when the route has none)
    if (route.HasExamples)
    {
      sb.AppendLine("        Examples =");
      sb.AppendLine("        [");
      IReadOnlyList<ExampleDefinition> examples = [.. route.Examples];
      for (int i = 0; i < examples.Count; i++)
      {
        bool exampleIsLast = i == examples.Count - 1;
        EmitExampleCapability(sb, examples[i], exampleIsLast);
      }

      sb.AppendLine("        ],");
    }

    // ReturnType (always emitted)
    (string returnTypeName, string returnTypeKind) = DescribeReturnType(route.Handler);
    sb.AppendLine("        ReturnType = new global::TimeWarp.Nuru.ReturnTypeCapability");
    sb.AppendLine("        {");
    sb.AppendLine($"          Name = \"{EmitterStringUtils.EscapeForStringLiteral(returnTypeName)}\",");
    sb.AppendLine($"          Kind = global::TimeWarp.Nuru.ReturnTypeKind.{returnTypeKind}");
    sb.AppendLine("        },");

    // Hints below are set only when the endpoint declares them; otherwise null and omitted from JSON.
    // [Destructive] / [Destructive(false)]
    if (route.Destructive is bool destructive)
    {
      sb.AppendLine($"        Destructive = {(destructive ? "true" : "false")},");
    }

    // [LocalOnly] / .LocalOnly()
    if (route.IsLocalOnly)
    {
      sb.AppendLine("        LocalOnly = true,");
    }

    // [OpenWorld] / [OpenWorld(false)]
    if (route.OpenWorld is bool openWorld)
    {
      sb.AppendLine($"        OpenWorld = {(openWorld ? "true" : "false")},");
    }

    // Operation Title, or [DisplayName] on a route class with no operation
    if (route.Title is not null)
    {
      sb.AppendLine($"        Title = \"{EmitterStringUtils.EscapeForStringLiteral(route.Title)}\",");
    }

    sb.AppendLine("      });");
  }

  /// <summary>
  /// Emits a single ParameterCapability initializer.
  /// </summary>
  private static void EmitParameterCapability(StringBuilder sb, ParameterDefinition param, bool isLast, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues, string? handlerTypeName = null)
  {
    string name = EmitterStringUtils.EscapeForStringLiteral(param.Name);
    string type = EmitterStringUtils.EscapeForStringLiteral(param.IsRaw && param.TypeConstraint is null ? "string[]" : param.TypeConstraint ?? "string");
    string required = param.IsOptional ? "false" : "true";
    string isCatchAll = param.IsCatchAll ? "true" : "false";

    sb.AppendLine("            new global::TimeWarp.Nuru.ParameterCapability");
    sb.AppendLine("            {");
    sb.AppendLine($"              Name = \"{name}\",");
    sb.AppendLine($"              Type = \"{type}\",");
    sb.AppendLine($"              Required = {required},");
    sb.AppendLine($"              IsCatchAll = {isCatchAll},");

    if (param.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(param.Description);
      sb.AppendLine($"              Description = \"{description}\",");
    }

    if (param.DefaultValue is not null)
    {
      string defaultValue = EmitterStringUtils.EscapeForStringLiteral(param.DefaultValue);
      sb.AppendLine($"              DefaultValue = \"{defaultValue}\",");
    }

    // Use resolved CLR type name first; fall back to the handler's parameter type when the pattern
    // has no type annotation, or when its annotation is a bare name (`{x:Inner}` resolves to
    // `global::Inner`) that only the handler parameter type qualifies.
    string[]? allowedValues = ExtractEnumValues(param.ResolvedClrTypeName, enumValues)
      ?? ExtractEnumValues(handlerTypeName, enumValues);
    if (allowedValues is not null)
    {
      sb.Append("              AllowedValues = [");
      for (int i = 0; i < allowedValues.Length; i++)
      {
        if (i > 0)
          sb.Append(", ");

        sb.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(allowedValues[i])}\"");
      }

      sb.AppendLine("],");
    }

    string comma = isLast ? "" : ",";
    sb.AppendLine($"            }}{comma}");
  }

  /// <summary>
  /// Emits a single OptionCapability initializer.
  /// </summary>
  private static void EmitOptionCapability(StringBuilder sb, OptionDefinition option, bool isLast, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues, string? handlerTypeName = null)
  {
    string name = EmitterStringUtils.EscapeForStringLiteral(option.LongForm ?? option.ShortForm ?? "");
    string typeSource = option.CapabilityType ?? option.TypeConstraint ?? (option.IsFlag ? "bool" : "string");
    string type = EmitterStringUtils.EscapeForStringLiteral(typeSource);
    bool capabilityRequired = option.CapabilityRequired ?? !option.IsOptional;
    string required = capabilityRequired ? "true" : "false";
    string isFlag = option.IsFlag ? "true" : "false";
    string isRepeated = option.IsRepeated ? "true" : "false";

    sb.AppendLine("            new global::TimeWarp.Nuru.OptionCapability");
    sb.AppendLine("            {");
    sb.AppendLine($"              Name = \"{name}\",");

    if (option.ShortForm is not null)
    {
      string alias = EmitterStringUtils.EscapeForStringLiteral(option.ShortForm);
      sb.AppendLine($"              Alias = \"{alias}\",");
    }

    sb.AppendLine($"              Type = \"{type}\",");
    sb.AppendLine($"              Required = {required},");
    sb.AppendLine($"              IsFlag = {isFlag},");
    sb.AppendLine($"              IsRepeated = {isRepeated},");

    if (option.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(option.Description);
      sb.AppendLine($"              Description = \"{description}\",");
    }

    // Only the display value. The code literal can be default!, null!, or a field reference.
    string? shownDefault = option.CapabilityDefaultValue;
    if (!string.IsNullOrEmpty(shownDefault))
    {
      string defaultValue = EmitterStringUtils.EscapeForStringLiteral(shownDefault);
      sb.AppendLine($"              DefaultValue = \"{defaultValue}\",");
    }

    // Use resolved CLR type name first; fall back to the handler's parameter type when the pattern
    // has no type annotation, or when its annotation is a bare name (`{x:Inner}` resolves to
    // `global::Inner`) that only the handler parameter type qualifies.
    string[]? allowedValues = ExtractEnumValues(option.ResolvedClrTypeName, enumValues)
      ?? ExtractEnumValues(handlerTypeName, enumValues);
    if (allowedValues is not null)
    {
      sb.Append("              AllowedValues = [");
      for (int i = 0; i < allowedValues.Length; i++)
      {
        if (i > 0)
          sb.Append(", ");

        sb.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(allowedValues[i])}\"");
      }

      sb.AppendLine("],");
    }

    // A JSON member publishes the schema of the type its binder deserializes into, from the same
    // generated NuruJsonMemberContext the --json-args binder uses.
    if (option.IsJsonValue && option.ResolvedClrTypeName is string jsonType)
    {
      string nullable = option.ParameterIsOptional ? "true" : "false";
      sb.AppendLine($"              Schema = global::TimeWarp.Nuru.NuruJsonMemberSchema.Create(global::TimeWarp.Nuru.Generated.NuruJsonMemberContext.Default, typeof({jsonType.TrimEnd('?')}), {nullable}{JsonStringTypeArguments(option.JsonStringTypes)}),");
    }

    string comma = isLast ? "" : ",";
    sb.AppendLine($"            }}{comma}");
  }

  /// <summary>
  /// The stringTypes and uuidTypes arguments of NuruJsonMemberSchema.Create: types whose own converter
  /// writes a string, which the exporter would otherwise publish untyped. Empty when there are none.
  /// </summary>
  private static string JsonStringTypeArguments(EquatableArray<JsonStringType> types)
  {
    if (types.Length == 0)
      return "";

    string stringTypes = string.Join(", ", types.Select(type => $"typeof({type.TypeName})"));
    string uuidTypes = string.Join(", ", types.Where(type => type.IsUuid).Select(type => $"typeof({type.TypeName})"));
    return uuidTypes.Length == 0
      ? $", stringTypes: [{stringTypes}]"
      : $", stringTypes: [{stringTypes}], uuidTypes: [{uuidTypes}]";
  }

  /// <summary>
  /// Emits a single ExampleCapability initializer.
  /// </summary>
  private static void EmitExampleCapability(StringBuilder sb, ExampleDefinition example, bool isLast)
  {
    string command = EmitterStringUtils.EscapeForStringLiteral(example.Command);

    sb.AppendLine("            new global::TimeWarp.Nuru.ExampleCapability");
    sb.AppendLine("            {");

    if (example.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(example.Description);
      sb.AppendLine($"              Command = \"{command}\",");
      sb.AppendLine($"              Description = \"{description}\"");
    }
    else
    {
      sb.AppendLine($"              Command = \"{command}\"");
    }

    string comma = isLast ? "" : ",";
    sb.AppendLine($"            }}{comma}");
  }

  /// <summary>
  /// Describes a handler's result: the CLR type name the invoker writes, without <c>global::</c>,
  /// and the ReturnTypeKind member name from the same output strategy the generated invoker uses.
  /// For <c>OneOf&lt;TSuccess, SharedProblemDetails&gt;</c> that is <c>TSuccess</c>, because the
  /// invoker unwraps the pair and sends the problem to stderr. Any other type is the awaited type.
  /// </summary>
  internal static (string Name, string Kind) DescribeReturnType(HandlerDefinition handler)
  {
    HandlerReturnType returnType = handler.ReturnType;
    if (!returnType.HasValue)
      return ("void", "Unit");

    string typeName = handler.ReturnsProblemPair && handler.SuccessTypeName is string successType
      ? successType
      : returnType.UnwrappedTypeName ?? returnType.FullTypeName;
    string kind = HandlerInvokerEmitter.GetOutputStrategy(typeName, handler.RenderedValueKind) switch
    {
      OutputStrategy.None => "Unit",
      OutputStrategy.Json => "Json",
      _ => "Primitive"
    };

    return (typeName.Replace("global::", "", StringComparison.Ordinal), kind);
  }

  /// <summary>
  /// Maps a MessageType string (PascalCase) to an EndpointKind enum member name.
  /// </summary>
  private static string MapMessageTypeToKind(string messageType) =>
    messageType switch
    {
      "Query" => "Query",
      "Command" => "Command",
      "IdempotentCommand" => "IdempotentCommand",
      _ => "Unspecified"
    };

  /// <summary>
  /// Extracts enum member names for a given CLR type name using the Roslyn compilation.
  /// Returns null if the type is not an enum or if compilation is unavailable.
  /// </summary>
  private static string[]? ExtractEnumValues(string? resolvedClrTypeName, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    if (resolvedClrTypeName is null)
      return null;

    string typeName = EnumInfoExtractor.Normalize(resolvedClrTypeName);

    return enumValues.TryGetValue(typeName, out ImmutableArray<string> values) && values.Length > 0
      ? [.. values]
      : null;
  }

}
