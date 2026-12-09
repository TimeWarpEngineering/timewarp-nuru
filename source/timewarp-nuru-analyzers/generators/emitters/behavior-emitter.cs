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
    StringBuilder sb,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (behaviors.Length == 0)
      return;

    sb.AppendLine("  // Static behavior fields (Singleton pattern with thread-safe lazy initialization)");

    foreach (BehaviorDefinition behavior in behaviors)
    {
      string fieldName = GetBehaviorFieldName(behavior);
      string constructorArgs = BuildConstructorArgs(behavior, services, loggerFactoryFieldName);

      string modifiers = HasLoggingDependency(behavior) ? "private static" : "private static readonly";
      sb.AppendLine(
        $"  {modifiers} global::System.Lazy<{behavior.FullTypeName}> {fieldName} = new(() => new {behavior.FullTypeName}({constructorArgs}));");
    }

    sb.AppendLine();
  }

  public static void EmitLoggingBehaviorResets(
    StringBuilder sb,
    ImmutableArray<BehaviorDefinition> behaviors,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (loggerFactoryFieldName is null || behaviors.IsDefaultOrEmpty)
      return;

    foreach (BehaviorDefinition behavior in behaviors.Where(HasLoggingDependency))
    {
      string constructorArgs = BuildConstructorArgs(behavior, services, loggerFactoryFieldName);
      sb.AppendLine($"    {GetBehaviorFieldName(behavior)} = new(() => new {behavior.FullTypeName}({constructorArgs}));");
    }
  }

  private static bool HasLoggingDependency(BehaviorDefinition behavior) =>
    behavior.ConstructorDependencies.Any(static dep => LoggerExpressions.IsLoggingServiceType(dep.ParameterTypeName));

  public static void EmitPipelineWrapper(
    StringBuilder sb,
    RouteDefinition route,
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

    ImmutableArray<BehaviorDefinition> applicableBehaviors = FilterBehaviorsForRoute(behaviors, route);

    if (applicableBehaviors.Length == 0)
    {
      if (route.Handler.HandlerKind == HandlerKind.Command)
      {
        EmitCommandCreation(sb, route, routeIndex, methodSuffix, ind, jsonArgsPath);
      }

      emitHandler();
      return;
    }

    EmitCommandCreation(sb, route, routeIndex, methodSuffix, ind, jsonArgsPath);

    EmitContextCreation(sb, route, routeIndex, methodSuffix, ind);

    EmitNestedBehaviorChain(sb, applicableBehaviors, route, routeIndex, indent, emitHandler);
  }

  private static ImmutableArray<BehaviorDefinition> FilterBehaviorsForRoute(
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition route)
  {
    HashSet<string> routeInterfaces = [.. route.ImplementedInterfaces];

    ImmutableArray<BehaviorDefinition>.Builder applicable = ImmutableArray.CreateBuilder<BehaviorDefinition>();

    foreach (BehaviorDefinition behavior in behaviors)
    {
      if (!behavior.IsFiltered)
      {
        applicable.Add(behavior);
      }
      else if (routeInterfaces.Contains(behavior.FilterTypeName!))
      {
        applicable.Add(behavior);
      }
    }

    return applicable.ToImmutable();
  }

  private static void EmitCommandCreation(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    string methodSuffix,
    string indent,
    bool jsonArgsPath)
  {
    if (CommandClassEmitter.HasCommandClass(route))
    {
      string className = CommandClassEmitter.GetCommandClassName(routeIndex, methodSuffix);

      sb.AppendLine($"{indent}// Create command instance for behaviors");
      sb.AppendLine($"{indent}var __command = new {className}");
      sb.AppendLine($"{indent}{{");

      foreach (ParameterDefinition param in route.Parameters)
      {
        string propertyName = CommandClassEmitter.GetParameterPropertyName(param);
        string varName = param.IsCatchAll
          ? $"__{param.CamelCaseName}_{routeIndex}"
          : CSharpIdentifierUtils.EscapeIfKeyword(param.CamelCaseName);

        sb.AppendLine($"{indent}  {propertyName} = {varName},");
      }

      foreach (OptionDefinition option in route.Options)
      {
        string propertyName = CommandClassEmitter.GetOptionPropertyName(option);
        string varName = option.IsFlag
          ? CSharpIdentifierUtils.EscapeIfKeyword(ToCamelCase(option.LongForm ?? option.ShortForm ?? "flag"))
          : CSharpIdentifierUtils.EscapeIfKeyword(option.ParameterName ?? ToCamelCase(option.LongForm ?? option.ShortForm ?? "value"));

        sb.AppendLine($"{indent}  {propertyName} = {varName},");
      }

      sb.AppendLine($"{indent}}};");
      sb.AppendLine();
    }
    else if (route.Handler.HandlerKind == HandlerKind.Command)
    {
      CommandConstructionEmitter.Emit(sb, route, routeIndex, indent, jsonArgsPath);
    }
  }

  private static void EmitContextCreation(
    StringBuilder sb,
    RouteDefinition route,
    int routeIndex,
    string methodSuffix,
    string indent)
  {
    string commandName = EmitterStringUtils.EscapeForStringLiteral(route.FullPattern);
    string commandTypeName = CommandClassEmitter.HasCommandClass(route)
      ? CommandClassEmitter.GetCommandClassName(routeIndex, methodSuffix)
      : (route.Handler.FullTypeName ?? $"Route_{routeIndex}");

    sb.AppendLine($"{indent}// Create behavior context");
    sb.AppendLine($"{indent}var __behaviorContext = new global::TimeWarp.Nuru.BehaviorContext");
    sb.AppendLine($"{indent}{{");
    sb.AppendLine($"{indent}  CommandName = \"{commandName}\",");
    sb.AppendLine($"{indent}  CommandTypeName = \"{commandTypeName}\",");
    sb.AppendLine($"{indent}  CancellationToken = cancellationToken,");
    sb.AppendLine($"{indent}  Command = __command");
    sb.AppendLine($"{indent}}};");
    sb.AppendLine();
  }

  private static void EmitNestedBehaviorChain(
    StringBuilder sb,
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition route,
    int routeIndex,
    int indent,
    Action emitHandler)
  {
    string ind = new(' ', indent);

    sb.AppendLine($"{ind}// Execute pipeline: behaviors wrap handler");

    EmitBehaviorCall(sb, behaviors, route, 0, routeIndex, indent, emitHandler);
  }

  private static void EmitBehaviorCall(
    StringBuilder sb,
    ImmutableArray<BehaviorDefinition> behaviors,
    RouteDefinition route,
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

    BehaviorDefinition behavior = behaviors[behaviorIndex];
    string fieldName = GetBehaviorFieldName(behavior);

    if (behavior.IsFiltered)
    {
      string filterType = behavior.FilterTypeName!;

      sb.AppendLine($"{ind}// Create typed context for filtered behavior");
      sb.AppendLine($"{ind}var __typedContext_{behaviorIndex} = new global::TimeWarp.Nuru.BehaviorContext<{filterType}>");
      sb.AppendLine($"{ind}{{");
      sb.AppendLine($"{ind}  CommandName = __behaviorContext.CommandName,");
      sb.AppendLine($"{ind}  CommandTypeName = __behaviorContext.CommandTypeName,");
      sb.AppendLine($"{ind}  CancellationToken = __behaviorContext.CancellationToken,");
      sb.AppendLine($"{ind}  Command = ({filterType})__command");
      sb.AppendLine($"{ind}}};");

      sb.AppendLine($"{ind}await {fieldName}.Value.HandleAsync(__typedContext_{behaviorIndex}, async () =>");
    }
    else
    {
      sb.AppendLine($"{ind}await {fieldName}.Value.HandleAsync(__behaviorContext, async () =>");
    }

    sb.AppendLine($"{ind}{{");

    EmitBehaviorCall(sb, behaviors, route, behaviorIndex + 1, routeIndex, indent + 2, emitHandler);

    sb.AppendLine($"{ind}}}).ConfigureAwait(false);");
  }

  private static string BuildConstructorArgs(
    BehaviorDefinition behavior,
    ImmutableArray<ServiceDefinition> services,
    string? loggerFactoryFieldName)
  {
    if (behavior.ConstructorDependencies.Length == 0)
      return string.Empty;

    List<string> args = [];

    foreach (ParameterBinding dep in behavior.ConstructorDependencies)
    {
      string resolution = ResolveServiceForBehavior(dep.ParameterTypeName, services, loggerFactoryFieldName);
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

    ServiceDefinition? service = services.FirstOrDefault(s =>
      s.ServiceTypeName == serviceTypeName ||
      NormalizeTypeName(s.ServiceTypeName) == NormalizeTypeName(serviceTypeName));

    if (service is not null)
    {
      if (service.Lifetime == ServiceLifetime.Transient)
        return ServiceScopeExpressions.Construct(service, services, ServiceResolveMode.Command);

      return ServiceScopeExpressions.Read(service, services, ServiceResolveMode.Command);
    }

    return $"default! /* ERROR: Service {serviceTypeName} not registered */";
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  internal static string GetBehaviorFieldName(BehaviorDefinition behavior)
  {
    return $"__behavior_{behavior.SafeIdentifierName}";
  }

  private static string ToCamelCase(string value) => CSharpIdentifierUtils.ToCamelCase(value);
}
