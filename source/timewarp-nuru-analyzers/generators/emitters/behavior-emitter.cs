#region Purpose
// Emits pipeline behavior code for cross-cutting concerns.
// Generates behavior instance fields and nested lambda pipeline.
#endregion

#region Design
// - Each app owns its lazy behaviors. Constructor dependencies resolve on first use in that app.
// - Runtime dependencies come from the app root. Generated dependencies use app fields and ProcessInit
//   so the first command cannot dispose an instance a later command will use.
// - Behaviors apply in registration order, first is outermost. Global behaviors always apply; filtered
//   behaviors apply only when the route implements the filter interface.
// - Endpoint routes need `__command` even when no behavior applies, because HandlerInvokerEmitter.Emit
//   expects it for Command handlers.
// - Command initializers use CommandClassEmitter property names and the route matcher's __bound_
//   locals from CSharpIdentifierUtils.BindingLocal. String and untyped catch-alls keep indexed names.
// - BehaviorContext takes cancellationToken from ExecuteRouteAsync's parameter, the REPL per-command token.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class BehaviorEmitter
{
  public static void EmitBehaviorFields(
    StringBuilder stringBuilder,
    ImmutableArray<BehaviorDefinition> behaviors)
  {
    foreach (BehaviorDefinition behaviorDefinition in behaviors)
    {
      string fieldName = GetBehaviorFieldName(behaviorDefinition);
      stringBuilder.AppendLine($"  private sealed partial class __AppState {{ public global::System.Lazy<{behaviorDefinition.FullTypeName}> {fieldName} = null!; }}");
    }
  }

  public static void EmitBehaviorInitializers(
    StringBuilder stringBuilder,
    AppModel appModel,
    string suffix,
    string? loggerFactoryFieldName)
  {
    ImmutableArray<ServiceDefinition> services = [.. appModel.ServicesEquatableArray];
    string? provider = appModel.UseMicrosoftDependencyInjection ? $"GetServiceProvider{suffix}(__fw_NuruApp!)" : null;
    string indent = suffix.Length == 0 ? "    " : "      ";
    foreach (BehaviorDefinition behaviorDefinition in appModel.BehaviorsEquatableArray.DistinctBy(static eachBehaviorDefinition => eachBehaviorDefinition.FullTypeName))
    {
      string constructorArgs = string.Join(", ", behaviorDefinition.ConstructorDependenciesEquatableArray.Select(
        parameterBinding => ResolveServiceForBehavior(parameterBinding.ParameterTypeName, services, provider, loggerFactoryFieldName)));
      stringBuilder.AppendLine($"{indent}__State.{GetBehaviorFieldName(behaviorDefinition)} = new(() => __State.Own(new {behaviorDefinition.FullTypeName}({constructorArgs})));");
    }
  }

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
          : CSharpIdentifierUtils.BindingLocal(parameterDefinition.CamelCaseName);

        ParameterBinding? parameterBinding = routeDefinition.HandlerDefinition.ParametersEquatableArray
          .FirstOrDefault(candidateParameterBinding => candidateParameterBinding.BindingSource == BindingSource.Parameter && candidateParameterBinding.SourceName == parameterDefinition.Name);
        string argument = HandlerInvokerEmitter.RouteArgument(parameterBinding, parameterDefinition, varName);
        stringBuilder.AppendLine($"{indent}  {propertyName} = {argument},");
      }

      foreach (OptionDefinition optionDefinition in routeDefinition.Options)
      {
        string propertyName = CommandClassEmitter.GetOptionPropertyName(optionDefinition);
        string varName = optionDefinition.IsFlag
          ? CSharpIdentifierUtils.BindingLocal(ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "flag"))
          : CSharpIdentifierUtils.BindingLocal(optionDefinition.ParameterName ?? ToCamelCase(optionDefinition.LongForm ?? optionDefinition.ShortForm ?? "value"));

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

      stringBuilder.AppendLine($"{ind}await __State.{fieldName}.Value.HandleAsync(__typedContext_{behaviorIndex}, async () =>");
    }
    else
    {
      stringBuilder.AppendLine($"{ind}await __State.{fieldName}.Value.HandleAsync(__behaviorContext, async () =>");
    }

    stringBuilder.AppendLine($"{ind}{{");

    EmitBehaviorCall(stringBuilder, behaviors, routeDefinition, behaviorIndex + 1, routeIndex, indent + 2, emitHandler);

    stringBuilder.AppendLine($"{ind}}}).ConfigureAwait(false);");
  }

  private static string ResolveServiceForBehavior(
    string serviceTypeName,
    ImmutableArray<ServiceDefinition> services,
    string? provider,
    string? loggerFactoryFieldName)
  {
    if (provider is not null)
    {
      if (LoggerExpressions.IsLoggingServiceType(serviceTypeName))
        return LoggerExpressions.Resolve(serviceTypeName, loggerFactoryFieldName);

      if (!ServiceResolverEmitter.IsConfigurationType(serviceTypeName))
        return $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{serviceTypeName}>({provider})";
    }

    if (FrameworkServices.IsFrameworkServiceType(serviceTypeName))
      return FrameworkServices.GetFieldRead(serviceTypeName);

    if (FrameworkServices.IsMediatorServiceType(serviceTypeName))
      return FrameworkServices.MediatorExpression;

    ServiceDefinition? serviceDefinition = services.FirstOrDefault(eachServiceDefinition =>
      eachServiceDefinition.ServiceTypeName == serviceTypeName ||
      CSharpIdentifierUtils.WithoutGlobalPrefix(eachServiceDefinition.ServiceTypeName) == CSharpIdentifierUtils.WithoutGlobalPrefix(serviceTypeName));

    if (serviceDefinition is not null)
    {
      if (serviceDefinition.ServiceLifetime == ServiceLifetime.Transient)
        return $"__State.Own({ServiceScopeExpressions.Construct(serviceDefinition, services, ServiceResolveMode.ProcessInit)})";

      return ServiceScopeExpressions.Read(serviceDefinition, ServiceResolveMode.ProcessInit);
    }

    return $"default! /* ERROR: Service {serviceTypeName} not registered */";
  }

  internal static string GetBehaviorFieldName(BehaviorDefinition behaviorDefinition)
  {
    return $"__behavior_{CSharpIdentifierUtils.TypeNameSuffix(behaviorDefinition.FullTypeName)}";
  }

  private static string ToCamelCase(string value) => CSharpIdentifierUtils.ToCamelCase(value);
}
