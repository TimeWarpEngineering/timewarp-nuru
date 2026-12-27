#region Purpose
// Command/query handler invocation, renderer lookup and service resolution for HandlerInvokerEmitter.
#endregion

#region Design
// - Nested handlers keep the direct call when the app opts out of the mediator or no generated mediator
//   exists.
// - IOptions<T> parameters bind from the route's configuration local in source-gen direct invoke; runtime DI
//   keeps GetRequiredService so services.Configure<T> supplies the instance.
// - When there is no generated mediator or no handler is visible at build time,
//   InterceptorEmitter.EmitMissingHandlerOnDispatch has already returned 1 before the behavior pipeline.
//   Nothing is emitted here, so a behavior lambda never holds a `return 1;` and __GetMediator() is never
//   referenced.
// - The problem-details branch sets ExitCode and skips success rendering. It must not `return` a value:
//   INuruBehavior proceeds with Func<ValueTask>, and the caller returns Environment.ExitCode after the
//   pipeline.
// - A registered IResponseRenderer<T> wins over OutputStrategy; SharedProblemDetails goes to stderr, through
//   a renderer when one is available. Renderer lookup order is runtime DI, a source-gen registration, then
//   the visible renderer.
// - EmitProblemRendererMethod (`__RenderProblem{suffix}`, the app's NuruApp.ProblemRenderer) is emitted
//   exactly when a problem renderer may exist, uses the same lookup order as a problem pair, and returns null
//   when there is none. TryRenderProblem is synchronous and can run outside a command lease. Transient
//   renderers own their transient graph for one render. Cached renderers use the process resolver.
// - Service resolution for a renderer matches registrations with or without `global::`, as
//   ResolveServiceForCommand does, and returns null on no match so a missing renderer falls through to a
//   visible one.
// - Well-known services resolve directly even with runtime DI.
// - A null captured result writes nothing, as the CLI does.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class HandlerInvokerEmitter
{
  private static void EmitCommandInvocation(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, ImmutableArray<ServiceDefinition> services, string indent, bool commandAlreadyCreated = false, string? loggerFactoryFieldName = null, bool useRuntimeDI = false, string runtimeDISuffix = "", ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, bool useDirectInvoke = false, bool hasGeneratedMediator = false, bool jsonArgsPath = false, string? captureResultInto = null, bool verbatimRendererOutput = false)
  {
    HandlerDefinition handlerDefinition = routeDefinition.HandlerDefinition;
    string commandTypeName = handlerDefinition.FullTypeName ?? "UnknownCommand";
    string handlerTypeName = handlerDefinition.NestedHandlerTypeName ?? $"{commandTypeName}.Handler";
    bool directInvoke = handlerDefinition.NestedHandlerTypeName is not null
      && (useDirectInvoke || !hasGeneratedMediator);

    if (!commandAlreadyCreated)
      CommandConstructionEmitter.Emit(stringBuilder, routeDefinition, routeIndex, indent, jsonArgsPath);

    if (directInvoke)
    {
      if (handlerDefinition.ConstructorDependenciesEquatableArray.Length > 0)
      {
        stringBuilder.AppendLine($"{indent}// Resolve handler constructor dependencies");
        foreach (ParameterBinding dependencyParameterBinding in handlerDefinition.ConstructorDependenciesEquatableArray)
        {
          if (!useRuntimeDI && ServiceResolverEmitter.TryEmitConstructorOptions(stringBuilder, dependencyParameterBinding, indent))
            continue;

          string resolution = ResolveServiceForCommand(dependencyParameterBinding.ParameterTypeName, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);
          stringBuilder.AppendLine(
            $"{indent}{dependencyParameterBinding.ParameterTypeName} {CSharpIdentifierUtils.ConstructorLocal(dependencyParameterBinding.ParameterName)} = {resolution};");
        }

        stringBuilder.AppendLine();
      }

      stringBuilder.AppendLine($"{indent}// Create handler and invoke");
      string constructorArgs = string.Join(", ", handlerDefinition.ConstructorDependenciesEquatableArray.Select(parameterBinding => CSharpIdentifierUtils.ConstructorLocal(parameterBinding.ParameterName)));
      stringBuilder.AppendLine(
        $"{indent}{handlerTypeName} __handler = new({constructorArgs});");

      if (handlerDefinition.HandlerReturnType.HasValue)
      {
        string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;
        stringBuilder.AppendLine(
          $"{indent}{resultTypeName} __result = await __handler.Handle(__command, cancellationToken);");
        EmitCommandResultOrCapture(stringBuilder, indent, handlerDefinition, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, captureResultInto, verbatimRendererOutput);
      }
      else
      {
        stringBuilder.AppendLine(
          $"{indent}await __handler.Handle(__command, cancellationToken);");
      }

      return;
    }

    if (!useRuntimeDI && !hasGeneratedMediator)
    {
      stringBuilder.AppendLine($"{indent}// Unreachable: exited 1 before dispatch (no generated mediator).");
      return;
    }

    if (InterceptorEmitter.IsMissingHandler(handlerDefinition))
    {
      stringBuilder.AppendLine($"{indent}// Unreachable: exited 1 before dispatch (no visible handler).");
      return;
    }

    string mediatorExpression = useRuntimeDI
      ? $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<global::TimeWarp.Mediator.IMediator>(GetResolutionProvider{runtimeDISuffix}(app))"
      : "__GetMediator()";
    stringBuilder.AppendLine($"{indent}global::TimeWarp.Mediator.IMediator __mediator = {mediatorExpression};");
    if (handlerDefinition.HandlerReturnType.HasValue)
    {
      string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;
      stringBuilder.AppendLine(
        $"{indent}{resultTypeName} __result = await __mediator.Send(__command, cancellationToken);");
      EmitCommandResultOrCapture(stringBuilder, indent, handlerDefinition, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, captureResultInto, verbatimRendererOutput);
    }
    else
    {
      stringBuilder.AppendLine(
        $"{indent}await __mediator.Send(__command, cancellationToken);");
    }
  }

  private static void EmitCommandResultOrCapture(
    StringBuilder stringBuilder,
    string indent,
    HandlerDefinition handlerDefinition,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix,
    string? captureResultInto,
    bool verbatimRendererOutput)
  {
    if (captureResultInto is not null)
    {
      stringBuilder.AppendLine($"{indent}{captureResultInto} = __result;");
      return;
    }

    EmitCommandResult(stringBuilder, indent, handlerDefinition, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, verbatimRendererOutput: verbatimRendererOutput);
  }

  private static void EmitCommandResult(
    StringBuilder stringBuilder,
    string indent,
    HandlerDefinition handlerDefinition,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix,
    string terminal = "app.Terminal",
    bool verbatimRendererOutput = false)
  {
    if (!handlerDefinition.HandlerReturnType.HasValue)
      return;

    string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;
    string valueName = "__result";
    string valueType = resultTypeName;
    ResultValueKind resultValueKind = handlerDefinition.HandlerReturnType.ResultValueKind;
    RendererLookup rendererLookup = new(services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);

    string bodyIndent = indent;
    bool problemPair = false;
    if (handlerDefinition.ReturnsProblemPair && handlerDefinition.SuccessTypeName is string successType)
    {
      problemPair = true;
      stringBuilder.AppendLine($"{indent}if (__result.IsT1)");
      stringBuilder.AppendLine($"{indent}{{");
      stringBuilder.AppendLine($"{indent}  {ProblemDetailsTypeName} __problem = __result.AsT1;");
      string writeProblem = verbatimRendererOutput ? $"{terminal}.Error.Write" : $"{terminal}.WriteErrorLine";
      EmitRendererOrFallback(
        stringBuilder,
        indent + "  ",
        rendererLookup,
        ProblemDetailsTypeName,
        handlerDefinition.ProblemRendererTypeName,
        "__problem",
        "__problemRenderer",
        writeProblem,
        fallbackIndent =>
        {
          stringBuilder.AppendLine($"{fallbackIndent}{terminal}.WriteErrorLine($\"{{__problem.Type}} {{__problem.Title}}\");");
          stringBuilder.AppendLine($"{fallbackIndent}if (!string.IsNullOrEmpty(__problem.Detail))");
          stringBuilder.AppendLine($"{fallbackIndent}  {terminal}.WriteErrorLine(__problem.Detail);");
        });
      stringBuilder.AppendLine($"{indent}  int __status = __problem.Status is >= 1 and <= 255 ? __problem.Status.Value : 1;");
      stringBuilder.AppendLine($"{indent}  global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode = __status;");
      stringBuilder.AppendLine($"{indent}}}");
      stringBuilder.AppendLine($"{indent}else");
      stringBuilder.AppendLine($"{indent}{{");
      bodyIndent = indent + "  ";
      stringBuilder.AppendLine($"{bodyIndent}{successType} __success = __result.AsT0;");
      valueName = "__success";
      valueType = successType;
      resultValueKind = handlerDefinition.SuccessResultValueKind;
    }

    string writeSuccess = verbatimRendererOutput ? $"{terminal}.Write" : $"{terminal}.WriteLine";
    EmitRendererOrFallback(
      stringBuilder,
      bodyIndent,
      rendererLookup,
      valueType,
      handlerDefinition.RendererTypeName,
      valueName,
      "__renderer",
      writeSuccess,
      fallbackIndent => EmitResultOutput(stringBuilder, fallbackIndent, valueType, resultValueKind, valueName, terminal));

    if (problemPair)
      stringBuilder.AppendLine($"{indent}}}");
  }

  internal static bool HasProblemRenderer(AppModel appModel, string? visibleRendererTypeName) =>
    appModel.UseMicrosoftDependencyInjection
    || visibleRendererTypeName is not null
    || FindRegisteredService(ProblemRendererServiceTypeName, appModel.ServicesEquatableArray) is not null;

  internal static void EmitProblemRendererMethod(StringBuilder stringBuilder, AppModel appModel, string methodSuffix, string? visibleRendererTypeName)
  {
    ImmutableArray<ServiceDefinition> services = appModel.ServicesEquatableArray;
    stringBuilder.AppendLine($"  private static string? __RenderProblem{methodSuffix}(NuruApp app, {ProblemDetailsTypeName} __problem)");
    stringBuilder.AppendLine("  {");
    if (appModel.UseMicrosoftDependencyInjection)
    {
      stringBuilder.AppendLine($"    {ProblemRendererServiceTypeName}? __problemRenderer = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<{ProblemRendererServiceTypeName}>(GetResolutionProvider{methodSuffix}(app));");
      stringBuilder.AppendLine("    if (__problemRenderer is not null)");
      stringBuilder.AppendLine("      return __problemRenderer.Render(__problem);");
    }
    else if (FindRegisteredService(ProblemRendererServiceTypeName, services) is ServiceDefinition registeredServiceDefinition)
    {
      stringBuilder.AppendLine("    _ = app;");
      if (registeredServiceDefinition.ServiceLifetime == ServiceLifetime.Transient)
      {
        string renderer = ServiceScopeExpressions.Construct(registeredServiceDefinition, services, ServiceResolveMode.Render);
        stringBuilder.AppendLine("    var __renderScope = new __AppState();");
        stringBuilder.AppendLine("    try");
        stringBuilder.AppendLine("    {");
        stringBuilder.AppendLine($"      return {renderer}.Render(__problem);");
        stringBuilder.AppendLine("    }");
        stringBuilder.AppendLine("    finally");
        stringBuilder.AppendLine("    {");
        stringBuilder.AppendLine("      __renderScope.DisposeAsync().AsTask().GetAwaiter().GetResult();");
        stringBuilder.AppendLine("    }");
      }
      else
      {
        string renderer = ServiceScopeExpressions.Read(registeredServiceDefinition, ServiceResolveMode.ProcessInit);
        stringBuilder.AppendLine($"    return {renderer}.Render(__problem);");
      }

      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
      return;
    }
    else
    {
      stringBuilder.AppendLine("    _ = app;");
    }

    stringBuilder.AppendLine(visibleRendererTypeName is not null
      ? $"    return new {visibleRendererTypeName}().Render(__problem);"
      : "    return null;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static ServiceDefinition? FindRegisteredService(string serviceTypeName, ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return null;

    string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(serviceTypeName);
    return services.FirstOrDefault(serviceDefinition =>
      serviceDefinition.CanConstruct
      && (serviceDefinition.ServiceTypeName == serviceTypeName || CSharpIdentifierUtils.WithoutGlobalPrefix(serviceDefinition.ServiceTypeName) == normalized));
  }

  private readonly record struct RendererLookup(
    ImmutableArray<ServiceDefinition> Services,
    ImmutableArray<HttpClientConfiguration> HttpClientConfigurations,
    string? LoggerFactoryFieldName,
    bool UseRuntimeDI,
    string RuntimeDISuffix);

  private static void EmitRendererOrFallback(
    StringBuilder stringBuilder,
    string indent,
    RendererLookup rendererLookup,
    string valueType,
    string? visibleRendererTypeName,
    string valueName,
    string rendererLocal,
    string write,
    Action<string> emitFallback)
  {
    string rendererService = $"global::TimeWarp.Contracts.IResponseRenderer<{valueType}>";
    if (rendererLookup.UseRuntimeDI)
    {
      stringBuilder.AppendLine($"{indent}{rendererService}? {rendererLocal} = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<{rendererService}>(GetResolutionProvider{rendererLookup.RuntimeDISuffix}(app));");
      stringBuilder.AppendLine($"{indent}if ({rendererLocal} is not null)");
      stringBuilder.AppendLine($"{indent}{{");
      stringBuilder.AppendLine($"{indent}  {write}({rendererLocal}.Render({valueName}));");
      stringBuilder.AppendLine($"{indent}}}");
      stringBuilder.AppendLine($"{indent}else");
      stringBuilder.AppendLine($"{indent}{{");
      if (visibleRendererTypeName is not null)
        stringBuilder.AppendLine($"{indent}  {write}(new {visibleRendererTypeName}().Render({valueName}));");
      else
        emitFallback(indent + "  ");
      stringBuilder.AppendLine($"{indent}}}");
      return;
    }

    string? registeredRenderer = TryResolveRegisteredService(
      rendererService,
      rendererLookup.Services,
      rendererLookup.HttpClientConfigurations,
      rendererLookup.LoggerFactoryFieldName,
      useRuntimeDI: false,
      rendererLookup.RuntimeDISuffix);
    if (registeredRenderer is not null)
      stringBuilder.AppendLine($"{indent}{write}({registeredRenderer}.Render({valueName}));");
    else if (visibleRendererTypeName is not null)
      stringBuilder.AppendLine($"{indent}{write}(new {visibleRendererTypeName}().Render({valueName}));");
    else
      emitFallback(indent);
  }

  private static string? TryResolveRegisteredService(
    string serviceTypeName,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix)
  {
    if (useRuntimeDI || services.IsDefaultOrEmpty)
      return null;

    string resolved = ResolveServiceForCommand(
      serviceTypeName,
      services,
      httpClientConfigurations,
      loggerFactoryFieldName,
      useRuntimeDI: false,
      runtimeDISuffix);
    if (resolved.Contains("ERROR: Service", StringComparison.Ordinal))
      return null;

    return resolved;
  }

  private static string ResolveServiceForCommand(string? serviceTypeName, ImmutableArray<ServiceDefinition> services, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, string? loggerFactoryFieldName, bool useRuntimeDI = false, string runtimeDISuffix = "")
  {
    if (string.IsNullOrEmpty(serviceTypeName))
      return "default!";

    if (serviceTypeName == "global::TimeWarp.Terminal.ITerminal")
      return "app.Terminal";
    if (serviceTypeName is "global::Microsoft.Extensions.Configuration.IConfiguration"
                        or "global::Microsoft.Extensions.Configuration.IConfigurationRoot")
    {
      return "configuration";
    }

    if (serviceTypeName == "global::TimeWarp.Nuru.NuruApp")
      return "app";

    return ServiceResolverEmitter.ResolveServiceExpression(serviceTypeName, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);
  }

  private static void EmitMethodInvocation(StringBuilder stringBuilder, RouteDefinition routeDefinition, string indent, string? captureResultInto)
  {
    HandlerDefinition handlerDefinition = routeDefinition.HandlerDefinition;
    string typeName = handlerDefinition.FullTypeName ?? "UnknownHandler";
    string methodName = handlerDefinition.MethodName ?? "Handle";
    string args = BuildArgumentList(routeDefinition);
    string awaitKeyword = handlerDefinition.IsAsync ? "await " : "";

    if (handlerDefinition.HandlerReturnType.HasValue)
    {
      string resultTypeName = handlerDefinition.HandlerReturnType.UnwrappedTypeName ?? handlerDefinition.HandlerReturnType.FullTypeName;

      stringBuilder.AppendLine(
        $"{indent}{resultTypeName} __result = {awaitKeyword}{typeName}.{methodName}({args});");
      EmitResultOrCapture(stringBuilder, indent, resultTypeName, handlerDefinition.HandlerReturnType.ResultValueKind, captureResultInto);
    }
    else
    {
      stringBuilder.AppendLine(
        $"{indent}{awaitKeyword}{typeName}.{methodName}({args});");
    }
  }

  private static void EmitResultOrCapture(StringBuilder stringBuilder, string indent, string? resultTypeName, ResultValueKind resultValueKind, string? captureResultInto)
  {
    if (captureResultInto is not null)
    {
      stringBuilder.AppendLine($"{indent}{captureResultInto} = __result;");
      return;
    }

    EmitResultOutput(stringBuilder, indent, resultTypeName, resultValueKind);
  }
}
