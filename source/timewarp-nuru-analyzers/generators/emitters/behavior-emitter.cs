#region Purpose
// Emits pipeline behavior code for cross-cutting concerns.
// Generates behavior instance fields and nested lambda pipeline.
#endregion

#region Design
// - Behaviors are static Lazy singletons built on first use after EnsureServicesInitialized; the routing
//   terminal service follows each call's terminal.
// - A behavior that takes a logger is rebuilt per app (EmitLoggingBehaviorResets) so it logs through that
//   app's factory, which is why its field is not readonly. Without a logging source every app shares one
//   NullLogger and nothing is rebuilt.
// - Behaviors apply in registration order, first is outermost. Global behaviors always apply; filtered
//   behaviors apply only when the route implements the filter interface.
// - Endpoint routes need `__command` even when no behavior applies, because HandlerInvokerEmitter.Emit
//   expects it for Command handlers.
// - The command initializer must use the variable names route-matcher-emitter generates (catch-all uses a
//   unique name, others need keyword escaping; flags use LongForm ?? ShortForm, value options use
//   ParameterName as written) and the property names CommandClassEmitter generates.
// - BehaviorContext takes cancellationToken from ExecuteRouteAsync's parameter, the REPL per-command token.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class BehaviorEmitter
{
  public static void EmitBehaviorFields(
    StringBuilder stringBuilder,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (behaviors.Length == 0)
      return;

    stringBuilder.AppendLine("  // Static behavior fields (Singleton pattern with thread-safe lazy initialization)");

    foreach (BehaviorDefinition behaviorDefinition in behaviors)
    {
      string fieldName = GetBehaviorFieldName(behaviorDefinition);
      string constructorArgs = BuildConstructorArgs(behaviorDefinition, services, loggerFactoryFieldName);

      string modifiers = HasLoggingDependency(behaviorDefinition) ? "private static" : "private static readonly";
      stringBuilder.AppendLine(
        $"  {modifiers} global::System.Lazy<{behaviorDefinition.FullTypeName}> {fieldName} = new(() => new {behaviorDefinition.FullTypeName}({constructorArgs}));");
    }

    stringBuilder.AppendLine();
  }

  public static void EmitLoggingBehaviorResets(
    StringBuilder stringBuilder,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (loggerFactoryFieldName is null || behaviors.IsDefaultOrEmpty)
      return;

    foreach (BehaviorDefinition behaviorDefinition in behaviors.Where(HasLoggingDependency))
    {
      string constructorArgs = BuildConstructorArgs(behaviorDefinition, services, loggerFactoryFieldName);
      stringBuilder.AppendLine($"    {GetBehaviorFieldName(behaviorDefinition)} = new(() => new {behaviorDefinition.FullTypeName}({constructorArgs}));");
    }
  }

  private static bool HasLoggingDependency(BehaviorDefinition behaviorDefinition) =>
    behaviorDefinition.ConstructorDependenciesEquatableArray.Any(static parameterBinding => LoggerExpressions.IsLoggingServiceType(parameterBinding.ParameterTypeName));

  public static void EmitPipelineWrapper(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<ServiceDefinition> services,
    int indent,
    Action emitHandler,
    string methodSuffix,
    bool jsonArgsPath = false)
  {
    if (behaviors.Length == 0)
    {
      emitHandler();
      return;
    }

    string ind = new(' ', indent);

    ImmutableArray<BehaviorDefinition> applicableBehaviors = FilterBehaviorsForRoute(behaviors, routeDefinition);

    if (applicableBehaviors.Length == 0)
    {
      if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command)
      {
        EmitCommandCreation(stringBuilder, routeDefinition, routeIndex, methodSuffix, ind, jsonArgsPath);
      }

      emitHandler();
      return;
    }

    EmitCommandCreation(stringBuilder, routeDefinition, routeIndex, methodSuffix, ind, jsonArgsPath);

    EmitContextCreation(stringBuilder, routeDefinition, routeIndex, methodSuffix, ind);

    EmitNestedBehaviorChain(stringBuilder, applicableBehaviors, routeDefinition, routeIndex, indent, emitHandler);
  }

  private static ImmutableArray<BehaviorDefinition> FilterBehaviorsForRoute(
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition routeDefinition)
  {
    HashSet<string> routeInterfaces = [.. routeDefinition.ImplementedInterfaces];

    ImmutableArray<BehaviorDefinition>.Builder applicableBuilder = ImmutableArray.CreateBuilder<BehaviorDefinition>();

    foreach (BehaviorDefinition behaviorDefinition in behaviors)
    {
      if (!behaviorDefinition.IsFiltered)
      {
        applicableBuilder.Add(behaviorDefinition);
      }
      else if (routeInterfaces.Contains(behaviorDefinition.FilterTypeName!))
      {
        applicableBuilder.Add(behaviorDefinition);
      }
    }

    return applicableBuilder.ToImmutable();
  }

  private static void EmitCommandCreation(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    string methodSuffix,
    string indent,
    bool jsonArgsPath)
  {
    if (CommandClassEmitter.HasCommandClass(routeDefinition))
    {
      string className = CommandClassEmitter.GetCommandClassName(routeIndex, methodSuffix);

      stringBuilder.AppendLine($"{indent}// Create command instance for behaviors");
      stringBuilder.AppendLine($"{indent}var __command = new {className}");
      stringBuilder.AppendLine($"{indent}{{");

      foreach (ParameterDefinition parameterDefinition in routeDefinition.Parameters)
      {
        string propertyName = CommandClassEmitter.GetParameterPropertyName(parameterDefinition);
        string varName = parameterDefinition.IsCatchAll
          ? $"__{parameterDefinition.CamelCaseName}_{routeIndex}"
          : CSharpIdentifierUtils.EscapeIfKeyword(parameterDefinition.CamelCaseName);

        ParameterBinding? parameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
          .FirstOrDefault(candidateParameterBinding => candidateParameterBinding.BindingSource == BindingSource.Parameter && candidateParameterBinding.SourceName == parameterDefinition.Name);
        string argument = HandlerInvokerEmitter.RouteArgument(parameterBinding, parameterDefinition, varName);
        stringBuilder.AppendLine($"{indent}  {propertyName} = {argument},");
      }

      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        string propertyName = CommandClassEmitter.GetOptionPropertyName(optionDefinition);
        string varName = optionDefinition.IsFlag
          ? CSharpIdentifierUtils.EscapeIfKeyword(ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "flag"))
          : CSharpIdentifierUtils.EscapeIfKeyword(optionDefinition.ParameterName ?? ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value"));

        ParameterBinding? parameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
          .FirstOrDefault(candidateParameterBinding => ReferenceEquals(OptionBindingMatcher.Match(routeDefinition, candidateParameterBinding), optionDefinition));
        string argument = HandlerInvokerEmitter.RouteArgument(parameterBinding, optionDefinition, varName);
        stringBuilder.AppendLine($"{indent}  {propertyName} = {argument},");
      }

      stringBuilder.AppendLine($"{indent}}};");
      stringBuilder.AppendLine();
    }
    else if (routeDefinition.HandlerDefinition.HandlerKind == HandlerKind.Command)
    {
      CommandConstructionEmitter.Emit(stringBuilder, routeDefinition, routeIndex, indent, jsonArgsPath);
    }
  }

  private static void EmitContextCreation(
    StringBuilder stringBuilder,
    RouteDefinition routeDefinition,
    int routeIndex,
    string methodSuffix,
    string indent)
  {
    string commandName = EmitterStringUtils.EscapeForStringLiteral(routeDefinition.FullPattern);
    string commandTypeName = CommandClassEmitter.HasCommandClass(routeDefinition)
      ? CommandClassEmitter.GetCommandClassName(routeIndex, methodSuffix)
      : (routeDefinition.HandlerDefinition.FullTypeName ?? $"Route_{routeIndex}");

    stringBuilder.AppendLine($"{indent}// Create behavior context");
    stringBuilder.AppendLine($"{indent}var __behaviorContext = new global::TimeWarp.Nuru.BehaviorContext");
    stringBuilder.AppendLine($"{indent}{{");
    stringBuilder.AppendLine($"{indent}  CommandName = \"{commandName}\",");
    stringBuilder.AppendLine($"{indent}  CommandTypeName = \"{commandTypeName}\",");
    stringBuilder.AppendLine($"{indent}  CancellationToken = cancellationToken,");
    stringBuilder.AppendLine($"{indent}  Command = __command");
    stringBuilder.AppendLine($"{indent}}};");
    stringBuilder.AppendLine();
  }

  private static void EmitNestedBehaviorChain(
    StringBuilder stringBuilder,
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition routeDefinition,
    int routeIndex,
    int indent,
    Action emitHandler)
  {
    string ind = new(' ', indent);

    stringBuilder.AppendLine($"{ind}// Execute pipeline: behaviors wrap handler");

    EmitBehaviorCall(stringBuilder, behaviors, routeDefinition, 0, routeIndex, indent, emitHandler);
  }

  private static void EmitBehaviorCall(
    StringBuilder stringBuilder,
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition routeDefinition,
    int behaviorIndex,
    int routeIndex,
    int indent,
    Action emitHandler)
  {
    string ind = new(' ', indent);

    if (behaviorIndex >= behaviors.Length)
    {
      emitHandler();
      return;
    }

    BehaviorDefinition behaviorDefinition = behaviors[behaviorIndex];
    string fieldName = GetBehaviorFieldName(behaviorDefinition);

    if (behaviorDefinition.IsFiltered)
    {
      string filterType = behaviorDefinition.FilterTypeName!;

      stringBuilder.AppendLine($"{ind}// Create typed context for filtered behavior");
      stringBuilder.AppendLine($"{ind}var __typedContext_{behaviorIndex} = new global::TimeWarp.Nuru.BehaviorContext<{filterType}>");
      stringBuilder.AppendLine($"{ind}{{");
      stringBuilder.AppendLine($"{ind}  CommandName = __behaviorContext.CommandName,");
      stringBuilder.AppendLine($"{ind}  CommandTypeName = __behaviorContext.CommandTypeName,");
      stringBuilder.AppendLine($"{ind}  CancellationToken = __behaviorContext.CancellationToken,");
      stringBuilder.AppendLine($"{ind}  Command = ({filterType})__command");
      stringBuilder.AppendLine($"{ind}}};");

      stringBuilder.AppendLine($"{ind}await {fieldName}.Value.HandleAsync(__typedContext_{behaviorIndex}, async () =>");
    }
    else
    {
      stringBuilder.AppendLine($"{ind}await {fieldName}.Value.HandleAsync(__behaviorContext, async () =>");
    }

    stringBuilder.AppendLine($"{ind}{{");

    EmitBehaviorCall(stringBuilder, behaviors, routeDefinition, behaviorIndex + 1, routeIndex, indent + 2, emitHandler);

    stringBuilder.AppendLine($"{ind}}}).ConfigureAwait(false);");
  }

  private static string BuildConstructorArgs(
    BehaviorDefinition behaviorDefinition,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (behaviorDefinition.ConstructorDependenciesEquatableArray.Length == 0)
      return string.Empty;

    List<string> args = [];

    foreach (ParameterBinding dependencyParameterBinding in behaviorDefinition.ConstructorDependenciesEquatableArray)
    {
      string resolution = ResolveServiceForBehavior(dependencyParameterBinding.ParameterTypeName, services, loggerFactoryFieldName);
      args.Add(resolution);
    }

    return string.Join(", ", args);
  }

  private static string ResolveServiceForBehavior(
    string? serviceTypeName,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (string.IsNullOrEmpty(serviceTypeName))
      return "default!";

    if (serviceTypeName is "global::TimeWarp.Terminal.ITerminal" or "TimeWarp.Terminal.ITerminal")
      return "__fw_ITerminal!";

    if (serviceTypeName.Contains("IConfiguration", StringComparison.Ordinal))
      return "configuration";

    if (serviceTypeName is "global::TimeWarp.Nuru.NuruApp" or "TimeWarp.Nuru.NuruApp" or "NuruApp")
      return "app";

    if (LoggerExpressions.IsLoggingServiceType(serviceTypeName))
      return LoggerExpressions.Resolve(serviceTypeName, loggerFactoryFieldName);

    if (FrameworkServices.IsMediatorServiceType(serviceTypeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? serviceDefinition = services.FirstOrDefault(eachServiceDefinition =>
      eachServiceDefinition.ServiceTypeName == serviceTypeName ||
      NormalizeTypeName(eachServiceDefinition.ServiceTypeName) == NormalizeTypeName(serviceTypeName));

    if (serviceDefinition is not null)
    {
      if (serviceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(serviceDefinition, services, ServiceResolveMode.Command);

      return ServiceScopeExpressions.Read(serviceDefinition, services, ServiceResolveMode.Command);
    }

    return $"default! /* ERROR: Service {serviceTypeName} not registered */";
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  internal static string GetBehaviorFieldName(BehaviorDefinition behaviorDefinition)
  {
    return $"__behavior_{behaviorDefinition.SafeIdentifierName}";
  }

  private static string ToCamelCase(string value) => CSharpIdentifierUtils.ToCamelCase(value);
}
