#region Purpose
// Emits the cached GetCapabilities builder and the PrintCapabilities method that serialize the app's
// capabilities DTO for AI agent discovery (--capabilities).
#endregion

#region Design
// NuruApp.Capabilities exposes the same instance in process. The output is a flat list of
// EndpointCapability objects with GroupPath arrays; group descriptions go in Groups (CapabilitiesGroupsEmitter).
// - Parameter and option CLR type: use the resolved CLR type name first, and fall back to the handler
//   parameter type when the pattern has no annotation or only a bare name (`{x:Inner}` resolves to
//   `global::Inner`) that only the handler parameter type qualifies.
// - An option default publishes the display value only, because the code literal can be default!, null!, or a
//   field reference.
// - Optional fields ([Destructive], [LocalOnly], [OpenWorld], Title, Details) are set only when declared,
//   otherwise null and omitted from JSON. Examples are omitted when a route has none; ReturnType is always
//   emitted.
// - ReturnType for OneOf<TSuccess, SharedProblemDetails> is TSuccess, because the generated invoker unwraps
//   the pair and sends the problem to stderr; any other type reports its awaited type.
// - A JSON member publishes the schema of the type its binder deserializes into, from the same generated
//   NuruJsonMemberContext the --json-args binder uses. The stringTypes and uuidTypes arguments cover types
//   whose own converter writes a string, which the exporter would publish untyped.
// - Enum member lookup returns null when the type is not an enum or no compilation is available.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CapabilitiesEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    stringBuilder.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse? __capabilities{methodSuffix};");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  // Built on first use and cached. NuruApp.CapabilitiesResponse and --capabilities share this instance.");
    stringBuilder.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse GetCapabilities{methodSuffix}() =>");
    stringBuilder.AppendLine($"    global::System.Threading.LazyInitializer.EnsureInitialized(ref __capabilities{methodSuffix}, BuildCapabilities{methodSuffix});");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static global::TimeWarp.Nuru.CapabilitiesResponse BuildCapabilities{methodSuffix}()");
    stringBuilder.AppendLine("  {");

    EmitResponseConstruction(stringBuilder, appModel, enumValues);

    stringBuilder.AppendLine("    return response;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static void PrintCapabilities{methodSuffix}(ITerminal terminal, string? groupFilter = null)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    global::TimeWarp.Nuru.CapabilitiesResponse response = groupFilter is null ? GetCapabilities{methodSuffix}() : GetCapabilities{methodSuffix}().FilterByGroup(groupFilter);");
    stringBuilder.AppendLine("    string json = global::System.Text.Json.JsonSerializer.Serialize(response, global::TimeWarp.Nuru.CapabilitiesJsonSerializerContext.Default.CapabilitiesResponse);");
    stringBuilder.AppendLine("    terminal.WriteLine(json);");
    stringBuilder.AppendLine("  }");

    EmitSearchCapabilities(stringBuilder, appModel, methodSuffix);
  }

  private static void EmitSearchCapabilities(StringBuilder stringBuilder, AppModel appModel, string methodSuffix)
  {
    string? nameLiteral = appModel.Name is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(appModel.Name)}\"" : null;

    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static async global::System.Threading.Tasks.Task<int> SearchCapabilitiesAsync{methodSuffix}(ITerminal terminal, string query, string? groupFilter = null)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    // Build nuru arguments");
    stringBuilder.AppendLine("    global::System.Collections.Generic.List<string> args = new()");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      \"search\",");
    stringBuilder.AppendLine($"      \"--cli\", {nameLiteral ?? "global::System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name!"},");
    stringBuilder.AppendLine("    };");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (groupFilter is not null)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      args.Add(\"--group\");");
    stringBuilder.AppendLine("      args.Add(groupFilter);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    args.Add(\"--query\");");
    stringBuilder.AppendLine("    args.Add(query);");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Execute nuru via Amuru (wrap in try-catch for missing tool)");
    stringBuilder.AppendLine("    global::TimeWarp.Amuru.CommandOutput output;");
    stringBuilder.AppendLine("    try");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      output = await global::TimeWarp.Amuru.Shell.Builder(\"nuru\")");
    stringBuilder.AppendLine("        .WithArguments([.. args])");
    stringBuilder.AppendLine("        .WithNoValidation()");
    stringBuilder.AppendLine("        .CaptureAsync().ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    catch (global::System.ComponentModel.Win32Exception)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      // nuru not found - show install instructions");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Search requires TimeWarp.Nuru.Search to be installed.\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Install with: dotnet tool install --global TimeWarp.Nuru.Search\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return 1;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    if (!output.Success)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Search requires TimeWarp.Nuru.Search to be installed.\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      await terminal.WriteErrorLineAsync(\"Install with: dotnet tool install --global TimeWarp.Nuru.Search\").ConfigureAwait(false);");
    stringBuilder.AppendLine("      return 1;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    await terminal.WriteLineAsync(output.Stdout).ConfigureAwait(false);");
    stringBuilder.AppendLine("    return 0;");
    stringBuilder.AppendLine("  }");
  }

  private static void EmitResponseConstruction(StringBuilder stringBuilder, AppModel appModel, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    string? nameLiteral = appModel.Name is not null ? $"\"{EmitterStringUtils.EscapeForStringLiteral(appModel.Name)}\"" : null;
    string version = EmitterStringUtils.EscapeForStringLiteral(appModel.Version ?? "0.0.0");

    stringBuilder.AppendLine("    global::System.Collections.Generic.List<global::TimeWarp.Nuru.EndpointCapability> __endpoints = new();");
    stringBuilder.AppendLine();

    ImmutableArray<RouteDefinition> routes = appModel.RoutesEquatableArray;
    for (int i = 0; i < routes.Length; i++)
    {
      RouteDefinition routeDefinition = routes[i];
      EmitEndpointCapabilityAdd(stringBuilder, routeDefinition, enumValues);
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.CapabilitiesResponse response = new()");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      Name = {nameLiteral ?? "global::System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name!"},");
    stringBuilder.AppendLine($"      Version = \"{version}\",");

    if (appModel.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(appModel.Description);
      stringBuilder.AppendLine($"      Description = \"{description}\",");
    }

    stringBuilder.AppendLine("      Endpoints = __endpoints.AsReadOnly(),");
    CapabilitiesGroupsEmitter.Emit(stringBuilder, routes);
    stringBuilder.AppendLine("      Invocation = global::TimeWarp.Nuru.InvocationCapability.StandardInvocationCapability");
    stringBuilder.AppendLine("    };");
  }

  private static void EmitEndpointCapabilityAdd(StringBuilder stringBuilder, RouteDefinition routeDefinition, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues)
  {
    string pattern = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern);
    IReadOnlyList<string> groupPathParts = routeDefinition.CatalogGroupPath;
    string kindValue = MapMessageTypeToKind(routeDefinition.MessageType);

    stringBuilder.AppendLine("    __endpoints.Add(");
    stringBuilder.AppendLine("      new global::TimeWarp.Nuru.EndpointCapability");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine($"        Pattern = \"{pattern}\",");

    stringBuilder.Append("        GroupPath = [");
    for (int i = 0; i < groupPathParts.Count; i++)
    {
      if (i > 0)
        stringBuilder.Append(", ");
      stringBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(groupPathParts[i])}\"");
    }

    stringBuilder.AppendLine("],");

    stringBuilder.Append("        Aliases = [");
    IReadOnlyList<string> aliases = [.. routeDefinition.AliasesEquatableArray];
    for (int i = 0; i < aliases.Count; i++)
    {
      if (i > 0)
        stringBuilder.Append(", ");
      stringBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(aliases[i])}\"");
    }

    stringBuilder.AppendLine("],");

    if (routeDefinition.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Description);
      stringBuilder.AppendLine($"        Description = \"{description}\",");
    }

    stringBuilder.AppendLine($"        Kind = global::TimeWarp.Nuru.EndpointKind.{kindValue},");

    stringBuilder.AppendLine("        Parameters =");
    stringBuilder.AppendLine("        [");
    IReadOnlyList<ParameterDefinition> parameters = [.. routeDefinition.Parameters];
    for (int i = 0; i < parameters.Count; i++)
    {
      ParameterDefinition parameterDefinition = parameters[i];
      bool paramIsLast = i == parameters.Count - 1;
      string? handlerTypeName = routeDefinition.HandlerDefinition.ParametersEquatableArray
        .FirstOrDefault(parameterBinding => parameterBinding.BindingSource == BindingSource.Parameter &&
          string.Equals(parameterBinding.SourceName, parameterDefinition.Name, StringComparison.OrdinalIgnoreCase))
        ?.ParameterTypeName;
      EmitParameterCapability(stringBuilder, parameterDefinition, paramIsLast, enumValues, handlerTypeName);
    }

    stringBuilder.AppendLine("        ],");

    stringBuilder.AppendLine("        Options =");
    stringBuilder.AppendLine("        [");
    IReadOnlyList<OptionDefinition> options = [.. routeDefinition.Options];
    for (int i = 0; i < options.Count; i++)
    {
      OptionDefinition optionDefinition = options[i];
      bool optionIsLast = i == options.Count - 1;
      string? handlerTypeName = routeDefinition.HandlerDefinition.ParametersEquatableArray
        .FirstOrDefault(parameterBinding => parameterBinding.BindingSource == BindingSource.Option &&
          string.Equals(parameterBinding.SourceName, optionDefinition.LongForm ?? optionDefinition.ShortForm, StringComparison.OrdinalIgnoreCase))
        ?.ParameterTypeName;
      EmitOptionCapability(stringBuilder, optionDefinition, optionIsLast, enumValues, handlerTypeName);
    }

    stringBuilder.AppendLine("        ],");

    if (routeDefinition.HasExamples)
    {
      stringBuilder.AppendLine("        Examples =");
      stringBuilder.AppendLine("        [");
      IReadOnlyList<ExampleDefinition> examples = [.. routeDefinition.ExamplesEquatableArray];
      for (int i = 0; i < examples.Count; i++)
      {
        bool exampleIsLast = i == examples.Count - 1;
        EmitExampleCapability(stringBuilder, examples[i], exampleIsLast);
      }

      stringBuilder.AppendLine("        ],");
    }

    (string returnTypeName, string returnTypeKind) = DescribeReturnType(routeDefinition.HandlerDefinition);
    stringBuilder.AppendLine("        ReturnType = new global::TimeWarp.Nuru.ReturnTypeCapability");
    stringBuilder.AppendLine("        {");
    stringBuilder.AppendLine($"          Name = \"{EmitterStringUtils.EscapeForStringLiteral(returnTypeName)}\",");
    stringBuilder.AppendLine($"          Kind = global::TimeWarp.Nuru.ReturnTypeKind.{returnTypeKind}");
    stringBuilder.AppendLine("        },");

    if (routeDefinition.Destructive is bool destructive)
    {
      stringBuilder.AppendLine($"        Destructive = {(destructive ? "true" : "false")},");
    }

    if (routeDefinition.IsLocalOnly)
    {
      stringBuilder.AppendLine("        LocalOnly = true,");
    }

    if (routeDefinition.OpenWorld is bool openWorld)
    {
      stringBuilder.AppendLine($"        OpenWorld = {(openWorld ? "true" : "false")},");
    }

    if (routeDefinition.Details is not null)
    {
      stringBuilder.AppendLine($"        Details = \"{EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Details)}\",");
    }

    if (routeDefinition.Title is not null)
    {
      stringBuilder.AppendLine($"        Title = \"{EmitterStringUtils.EscapeForStringLiteral(routeDefinition.Title)}\",");
    }

    stringBuilder.AppendLine("      });");
  }

  private static void EmitParameterCapability(StringBuilder stringBuilder, ParameterDefinition parameterDefinition, bool isLast, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues, string? handlerTypeName = null)
  {
    string name = EmitterStringUtils.EscapeForStringLiteral(parameterDefinition.Name);
    string type = EmitterStringUtils.EscapeForStringLiteral(parameterDefinition.IsRaw && parameterDefinition.TypeConstraint is null ? "string[]" : parameterDefinition.TypeConstraint ?? "string");
    string required = parameterDefinition.IsOptional ? "false" : "true";
    string isCatchAll = parameterDefinition.IsCatchAll ? "true" : "false";

    stringBuilder.AppendLine("            new global::TimeWarp.Nuru.ParameterCapability");
    stringBuilder.AppendLine("            {");
    stringBuilder.AppendLine($"              Name = \"{name}\",");
    stringBuilder.AppendLine($"              Type = \"{type}\",");
    stringBuilder.AppendLine($"              Required = {required},");
    stringBuilder.AppendLine($"              IsCatchAll = {isCatchAll},");

    if (parameterDefinition.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(parameterDefinition.Description);
      stringBuilder.AppendLine($"              Description = \"{description}\",");
    }

    if (parameterDefinition.DefaultValue is not null)
    {
      string defaultValue = EmitterStringUtils.EscapeForStringLiteral(parameterDefinition.DefaultValue);
      stringBuilder.AppendLine($"              DefaultValue = \"{defaultValue}\",");
    }

    string[]? allowedValues = ExtractEnumValues(parameterDefinition.ResolvedClrTypeName, enumValues)
      ?? ExtractEnumValues(handlerTypeName, enumValues);
    if (allowedValues is not null)
    {
      stringBuilder.Append("              AllowedValues = [");
      for (int i = 0; i < allowedValues.Length; i++)
      {
        if (i > 0)
          stringBuilder.Append(", ");

        stringBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(allowedValues[i])}\"");
      }

      stringBuilder.AppendLine("],");
    }

    string comma = isLast ? "" : ",";
    stringBuilder.AppendLine($"            }}{comma}");
  }

  private static void EmitOptionCapability(StringBuilder stringBuilder, OptionDefinition optionDefinition, bool isLast, IReadOnlyDictionary<string, ImmutableArray<string>> enumValues, string? handlerTypeName = null)
  {
    string name = EmitterStringUtils.EscapeForStringLiteral(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "");
    string typeSource = optionDefinition.CapabilityType ?? optionDefinition.TypeConstraint ?? (optionDefinition.IsFlag ? "bool" : "string");
    string type = EmitterStringUtils.EscapeForStringLiteral(typeSource);
    bool capabilityRequired = optionDefinition.CapabilityRequired ?? !optionDefinition.IsOptional;
    string required = capabilityRequired ? "true" : "false";
    string isFlag = optionDefinition.IsFlag ? "true" : "false";
    string isRepeated = optionDefinition.IsRepeated ? "true" : "false";

    stringBuilder.AppendLine("            new global::TimeWarp.Nuru.OptionCapability");
    stringBuilder.AppendLine("            {");
    stringBuilder.AppendLine($"              Name = \"{name}\",");

    if (optionDefinition.ShortForm is not null)
    {
      string alias = EmitterStringUtils.EscapeForStringLiteral(optionDefinition.ShortForm);
      stringBuilder.AppendLine($"              Alias = \"{alias}\",");
    }

    stringBuilder.AppendLine($"              Type = \"{type}\",");
    stringBuilder.AppendLine($"              Required = {required},");
    stringBuilder.AppendLine($"              IsFlag = {isFlag},");
    stringBuilder.AppendLine($"              IsRepeated = {isRepeated},");

    if (optionDefinition.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(optionDefinition.Description);
      stringBuilder.AppendLine($"              Description = \"{description}\",");
    }

    string? shownDefault = optionDefinition.CapabilityDefaultValue;
    if (!string.IsNullOrEmpty(shownDefault))
    {
      string defaultValue = EmitterStringUtils.EscapeForStringLiteral(shownDefault);
      stringBuilder.AppendLine($"              DefaultValue = \"{defaultValue}\",");
    }

    string[]? allowedValues = ExtractEnumValues(optionDefinition.ResolvedClrTypeName, enumValues)
      ?? ExtractEnumValues(handlerTypeName, enumValues);
    if (allowedValues is not null)
    {
      stringBuilder.Append("              AllowedValues = [");
      for (int i = 0; i < allowedValues.Length; i++)
      {
        if (i > 0)
          stringBuilder.Append(", ");

        stringBuilder.Append($"\"{EmitterStringUtils.EscapeForStringLiteral(allowedValues[i])}\"");
      }

      stringBuilder.AppendLine("],");
    }

    if (optionDefinition.IsJsonValue && optionDefinition.ResolvedClrTypeName is string jsonType)
    {
      string nullable = optionDefinition.ParameterIsOptional ? "true" : "false";
      stringBuilder.AppendLine($"              Schema = global::TimeWarp.Nuru.NuruJsonMemberSchema.Create(global::TimeWarp.Nuru.Generated.NuruJsonMemberContext.Default, typeof({jsonType.TrimEnd('?')}), {nullable}{JsonStringTypeArguments(optionDefinition.JsonStringTypesEquatableArray)}),");
    }

    string comma = isLast ? "" : ",";
    stringBuilder.AppendLine($"            }}{comma}");
  }

  private static string JsonStringTypeArguments(EquatableArray<JsonStringType> typesEquatableArray)
  {
    if (typesEquatableArray.Length == 0)
      return "";

    string stringTypes = string.Join(", ", typesEquatableArray.Select(jsonStringType => $"typeof({jsonStringType.TypeName})"));
    string uuidTypes = string.Join(", ", typesEquatableArray.Where(jsonStringType => jsonStringType.IsUuid).Select(jsonStringType => $"typeof({jsonStringType.TypeName})"));
    return uuidTypes.Length == 0
      ? $", stringTypes: [{stringTypes}]"
      : $", stringTypes: [{stringTypes}], uuidTypes: [{uuidTypes}]";
  }

  private static void EmitExampleCapability(StringBuilder stringBuilder, ExampleDefinition exampleDefinition, bool isLast)
  {
    string command = EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Command);

    stringBuilder.AppendLine("            new global::TimeWarp.Nuru.ExampleCapability");
    stringBuilder.AppendLine("            {");

    if (exampleDefinition.Description is not null)
    {
      string description = EmitterStringUtils.EscapeForStringLiteral(exampleDefinition.Description);
      stringBuilder.AppendLine($"              Command = \"{command}\",");
      stringBuilder.AppendLine($"              Description = \"{description}\"");
    }
    else
    {
      stringBuilder.AppendLine($"              Command = \"{command}\"");
    }

    string comma = isLast ? "" : ",";
    stringBuilder.AppendLine($"            }}{comma}");
  }

  internal static (string Name, string Kind) DescribeReturnType(HandlerDefinition handlerDefinition)
  {
    HandlerReturnType handlerReturnType = handlerDefinition.HandlerReturnType;
    if (!handlerReturnType.HasValue)
      return ("void", "Unit");

    string typeName = handlerDefinition.ReturnsProblemPair && handlerDefinition.SuccessTypeName is string successType
      ? successType
      : handlerReturnType.UnwrappedTypeName ?? handlerReturnType.FullTypeName;
    string kind = HandlerInvokerEmitter.GetOutputStrategy(typeName, handlerDefinition.RenderedResultValueKind) switch
    {
      OutputStrategy.None => "Unit",
      OutputStrategy.Json => "Json",
      _ => "Primitive"
    };

    return (typeName.Replace("global::", "", StringComparison.Ordinal), kind);
  }

  private static string MapMessageTypeToKind(string messageType) =>
    messageType switch
    {
      "Query" => "Query",
      "Command" => "Command",
      "IdempotentCommand" => "IdempotentCommand",
      _ => "Unspecified"
    };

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
