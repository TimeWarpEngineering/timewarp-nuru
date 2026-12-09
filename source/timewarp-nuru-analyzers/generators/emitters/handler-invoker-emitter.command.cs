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
//   when there is none. It runs outside a command, so a registered renderer is read as a process-lifetime
//   service.
// - Service resolution for a renderer matches registrations with or without `global::`, as
//   ResolveServiceForCommand does, and returns null on no match so a missing renderer falls through to a
//   visible one.
// - Well-known services resolve directly even with runtime DI.
// - A null captured result writes nothing, as the CLI does.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class HandlerInvokerEmitter
{
  private static void EmitCommandInvocation(StringBuilder sb, RouteDefinition route, int routeIndex, ImmutableArray<ServiceDefinition> services, string indent, bool commandAlreadyCreated = false, string? loggerFactoryFieldName = null, bool useRuntimeDI = false, string runtimeDISuffix = "", ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, bool useDirectInvoke = false, bool hasGeneratedMediator = false, bool jsonArgsPath = false, string? captureResultInto = null, bool verbatimRendererOutput = false)
  {
    HandlerDefinition handler = route.Handler;
    string commandTypeName = handler.FullTypeName ?? "UnknownCommand";
    string handlerTypeName = handler.NestedHandlerTypeName ?? $"{commandTypeName}.Handler";
    bool directInvoke = handler.NestedHandlerTypeName is not null
      && (useDirectInvoke || !hasGeneratedMediator);

    if (!commandAlreadyCreated)
      CommandConstructionEmitter.Emit(sb, route, routeIndex, indent, jsonArgsPath);

    if (directInvoke)
    {
      if (handler.ConstructorDependencies.Length > 0)
      {
        sb.AppendLine($"{indent}// Resolve handler constructor dependencies");
        foreach (ParameterBinding dep in handler.ConstructorDependencies)
        {
          if (!useRuntimeDI && ServiceResolverEmitter.TryEmitConstructorOptions(sb, dep, indent))
            continue;

          string resolution = ResolveServiceForCommand(dep.ParameterTypeName, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);
          sb.AppendLine(
            $"{indent}{dep.ParameterTypeName} __{dep.ParameterName} = {resolution};");
        }

        sb.AppendLine();
      }

      sb.AppendLine($"{indent}// Create handler and invoke");
      string constructorArgs = string.Join(", ", handler.ConstructorDependencies.Select(d => $"__{d.ParameterName}"));
      sb.AppendLine(
        $"{indent}{handlerTypeName} __handler = new({constructorArgs});");

      if (handler.ReturnType.HasValue)
      {
        string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;
        sb.AppendLine(
          $"{indent}{resultTypeName} result = await __handler.Handle(__command, cancellationToken);");
        EmitCommandResultOrCapture(sb, indent, handler, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, captureResultInto, verbatimRendererOutput);
      }
      else
      {
        sb.AppendLine(
          $"{indent}await __handler.Handle(__command, cancellationToken);");
      }

      return;
    }

    if (!useRuntimeDI && !hasGeneratedMediator)
    {
      sb.AppendLine($"{indent}// Unreachable: exited 1 before dispatch (no generated mediator).");
      return;
    }

    if (InterceptorEmitter.IsMissingHandler(handler))
    {
      sb.AppendLine($"{indent}// Unreachable: exited 1 before dispatch (no visible handler).");
      return;
    }

    string mediatorExpression = useRuntimeDI
      ? $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<global::TimeWarp.Mediator.IMediator>(GetResolutionProvider{runtimeDISuffix}(app))"
      : "__GetMediator()";
    sb.AppendLine($"{indent}global::TimeWarp.Mediator.IMediator __mediator = {mediatorExpression};");
    if (handler.ReturnType.HasValue)
    {
      string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;
      sb.AppendLine(
        $"{indent}{resultTypeName} result = await __mediator.Send(__command, cancellationToken);");
      EmitCommandResultOrCapture(sb, indent, handler, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, captureResultInto, verbatimRendererOutput);
    }
    else
    {
      sb.AppendLine(
        $"{indent}await __mediator.Send(__command, cancellationToken);");
    }
  }

  private static void EmitCommandResultOrCapture(
    StringBuilder sb,
    string indent,
    HandlerDefinition handler,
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
      sb.AppendLine($"{indent}{captureResultInto} = result;");
      return;
    }

    EmitCommandResult(sb, indent, handler, services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix, verbatimRendererOutput: verbatimRendererOutput);
  }

  private static void EmitCommandResult(
    StringBuilder sb,
    string indent,
    HandlerDefinition handler,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<HttpClientConfiguration> httpClientConfigurations,
    string? loggerFactoryFieldName,
    bool useRuntimeDI,
    string runtimeDISuffix,
    string terminal = "app.Terminal",
    bool verbatimRendererOutput = false)
  {
    if (!handler.ReturnType.HasValue)
      return;

    string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;
    string valueName = "result";
    string valueType = resultTypeName;
    ResultValueKind valueKind = handler.ReturnType.ValueKind;
    RendererLookup lookup = new(services, httpClientConfigurations, loggerFactoryFieldName, useRuntimeDI, runtimeDISuffix);

    string bodyIndent = indent;
    bool problemPair = false;
    if (handler.ReturnsProblemPair && handler.SuccessTypeName is string successType)
    {
      problemPair = true;
      sb.AppendLine($"{indent}if (result.IsT1)");
      sb.AppendLine($"{indent}{{");
      sb.AppendLine($"{indent}  {ProblemDetailsTypeName} __problem = result.AsT1;");
      string writeProblem = verbatimRendererOutput ? $"{terminal}.Error.Write" : $"{terminal}.WriteErrorLine";
      EmitRendererOrFallback(
        sb,
        indent + "  ",
        lookup,
        ProblemDetailsTypeName,
        handler.ProblemRendererTypeName,
        "__problem",
        "__problemRenderer",
        writeProblem,
        fallbackIndent =>
        {
          sb.AppendLine($"{fallbackIndent}{terminal}.WriteErrorLine($\"{{__problem.Type}} {{__problem.Title}}\");");
          sb.AppendLine($"{fallbackIndent}if (!string.IsNullOrEmpty(__problem.Detail))");
          sb.AppendLine($"{fallbackIndent}  {terminal}.WriteErrorLine(__problem.Detail);");
        });
      sb.AppendLine($"{indent}  int __status = __problem.Status is >= 1 and <= 255 ? __problem.Status.Value : 1;");
      sb.AppendLine($"{indent}  global::TimeWarp.Nuru.NuruCallContext.CurrentExitCode = __status;");
      sb.AppendLine($"{indent}}}");
      sb.AppendLine($"{indent}else");
      sb.AppendLine($"{indent}{{");
      bodyIndent = indent + "  ";
      sb.AppendLine($"{bodyIndent}{successType} __success = result.AsT0;");
      valueName = "__success";
      valueType = successType;
      valueKind = handler.SuccessValueKind;
    }

    string writeSuccess = verbatimRendererOutput ? $"{terminal}.Write" : $"{terminal}.WriteLine";
    EmitRendererOrFallback(
      sb,
      bodyIndent,
      lookup,
      valueType,
      handler.RendererTypeName,
      valueName,
      "__renderer",
      writeSuccess,
      fallbackIndent => EmitResultOutput(sb, fallbackIndent, valueType, valueKind, valueName, terminal));

    if (problemPair)
      sb.AppendLine($"{indent}}}");
  }

  internal static bool HasProblemRenderer(AppModel app, string? visibleRendererTypeName) =>
    app.UseMicrosoftDependencyInjection
    || visibleRendererTypeName is not null
    || FindRegisteredService(ProblemRendererServiceTypeName, app.Services) is not null;

  internal static void EmitProblemRendererMethod(StringBuilder sb, AppModel app, string methodSuffix, string? visibleRendererTypeName)
  {
    ImmutableArray<ServiceDefinition> services = app.Services;
    sb.AppendLine($"  private static string? __RenderProblem{methodSuffix}(NuruApp app, {ProblemDetailsTypeName} __problem)");
    sb.AppendLine("  {");
    if (app.UseMicrosoftDependencyInjection)
    {
      sb.AppendLine($"    {ProblemRendererServiceTypeName}? __problemRenderer = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<{ProblemRendererServiceTypeName}>(GetResolutionProvider{methodSuffix}(app));");
      sb.AppendLine("    if (__problemRenderer is not null)");
      sb.AppendLine("      return __problemRenderer.Render(__problem);");
    }
    else if (FindRegisteredService(ProblemRendererServiceTypeName, services) is ServiceDefinition registered)
    {
      string renderer = registered.Lifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(registered, services, ServiceResolveMode.ProcessInit)
        : ServiceScopeExpressions.Read(registered, services, ServiceResolveMode.ProcessInit);
      sb.AppendLine("    _ = app;");
      sb.AppendLine($"    return {renderer}.Render(__problem);");
      sb.AppendLine("  }");
      sb.AppendLine();
      return;
    }
    else
    {
      sb.AppendLine("    _ = app;");
    }

    sb.AppendLine(visibleRendererTypeName is not null
      ? $"    return new {visibleRendererTypeName}().Render(__problem);"
      : "    return null;");
    sb.AppendLine("  }");
    sb.AppendLine();
  }

  private static ServiceDefinition? FindRegisteredService(string serviceTypeName, ImmutableArray<ServiceDefinition> services)
  {
    if (services.IsDefaultOrEmpty)
      return null;

    string normalized = WithoutGlobalPrefix(serviceTypeName);
    return services.FirstOrDefault(service =>
      !service.IsInternalType
      && (service.ServiceTypeName == serviceTypeName || WithoutGlobalPrefix(service.ServiceTypeName) == normalized));
  }

  private static string WithoutGlobalPrefix(string typeName) =>
    typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;

  private readonly record struct RendererLookup(
    ImmutableArray<ServiceDefinition> Services,
    ImmutableArray<HttpClientConfiguration> HttpClientConfigurations,
    string? LoggerFactoryFieldName,
    bool UseRuntimeDI,
    string RuntimeDISuffix);

  private static void EmitRendererOrFallback(
    StringBuilder sb,
    string indent,
    RendererLookup lookup,
    string valueType,
    string? visibleRendererTypeName,
    string valueName,
    string rendererLocal,
    string write,
    Action<string> emitFallback)
  {
    string rendererService = $"global::TimeWarp.Contracts.IResponseRenderer<{valueType}>";
    if (lookup.UseRuntimeDI)
    {
      sb.AppendLine($"{indent}{rendererService}? {rendererLocal} = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetService<{rendererService}>(GetResolutionProvider{lookup.RuntimeDISuffix}(app));");
      sb.AppendLine($"{indent}if ({rendererLocal} is not null)");
      sb.AppendLine($"{indent}{{");
      sb.AppendLine($"{indent}  {write}({rendererLocal}.Render({valueName}));");
      sb.AppendLine($"{indent}}}");
      sb.AppendLine($"{indent}else");
      sb.AppendLine($"{indent}{{");
      if (visibleRendererTypeName is not null)
        sb.AppendLine($"{indent}  {write}(new {visibleRendererTypeName}().Render({valueName}));");
      else
        emitFallback(indent + "  ");
      sb.AppendLine($"{indent}}}");
      return;
    }

    string? registeredRenderer = TryResolveRegisteredService(
      rendererService,
      lookup.Services,
      lookup.HttpClientConfigurations,
      lookup.LoggerFactoryFieldName,
      useRuntimeDI: false,
      lookup.RuntimeDISuffix);
    if (registeredRenderer is not null)
      sb.AppendLine($"{indent}{write}({registeredRenderer}.Render({valueName}));");
    else if (visibleRendererTypeName is not null)
      sb.AppendLine($"{indent}{write}(new {visibleRendererTypeName}().Render({valueName}));");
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

  private static void EmitMethodInvocation(StringBuilder sb, RouteDefinition route, string indent, string? captureResultInto)
  {
    HandlerDefinition handler = route.Handler;
    string typeName = handler.FullTypeName ?? "UnknownHandler";
    string methodName = handler.MethodName ?? "Handle";
    string args = BuildArgumentList(handler);
    string awaitKeyword = handler.IsAsync ? "await " : "";

    if (handler.ReturnType.HasValue)
    {
      string resultTypeName = handler.ReturnType.UnwrappedTypeName ?? handler.ReturnType.FullTypeName;

      sb.AppendLine(
        $"{indent}{resultTypeName} result = {awaitKeyword}{typeName}.{methodName}({args});");
      EmitResultOrCapture(sb, indent, resultTypeName, handler.ReturnType.ValueKind, captureResultInto);
    }
    else
    {
      sb.AppendLine(
        $"{indent}{awaitKeyword}{typeName}.{methodName}({args});");
    }
  }

  private static void EmitResultOrCapture(StringBuilder sb, string indent, string? resultTypeName, ResultValueKind valueKind, string? captureResultInto)
  {
    if (captureResultInto is not null)
    {
      sb.AppendLine($"{indent}{captureResultInto} = result;");
      return;
    }

    EmitResultOutput(sb, indent, resultTypeName, valueKind);
  }
}
