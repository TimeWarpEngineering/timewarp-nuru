#region Purpose
// InterceptorEmitter partial: scope helpers, runtime DI infrastructure, logging and HttpClient fields.
#endregion

#region Design
// - A Scoped service that injects a session or command service is built per run in its command slot on the
//   call, tracked with the command, and cleared when the run ends.
// - Process instances (singletons, non-REPL Scoped) take the init lock so concurrent served calls build one.
//   Session and command fields belong to the call (`__NuruCall`) and need no lock; the command scope likewise
//   belongs to the call, so concurrent served calls each have one.
// - Runtime DI emits per app a static __ConfigureServices (from the lambda body when available, else from
//   registrations extracted at compile time) and GetServiceProvider. A service whose type equals its
//   implementation type uses the single type parameter form.
// - A static LoggerFactory field is emitted only for explicit AddLogging(); telemetry uses the runtime
//   `app.LoggerFactory`. AddLogging() with no configure delegate yields a factory with no providers.
// - Configure lambda bodies are normalized to end with a semicolon; HttpClient configuration handles both
//   block and expression bodies.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private static void EmitSourceGenScopeMethods
  (
    StringBuilder stringBuilder,
    ImmutableArray<ServiceDefinition> allServices,
    ImmutableArray<ServiceDefinition> cachedProcessServices
  )
  {
    ImmutableArray<ServiceDefinition> sessionServices = DependencyGraphBuilder.TopologicalSort
    (
      [.. allServices.Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.SessionScoped).DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)]
    );
    ImmutableArray<ServiceDefinition> commandServices = DependencyGraphBuilder.TopologicalSort
    (
      [.. allServices.Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.CommandScoped).DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)]
    );
    ImmutableArray<ServiceDefinition> replCommandServices = DependencyGraphBuilder.TopologicalSort
    (
      [
        .. allServices
          .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime is ServiceLifetime.CommandScoped or ServiceLifetime.Scoped)
          .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
      ]
    );

    stringBuilder.AppendLine("  private static T __TrackCommand<T>(T instance) where T : class");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (instance is global::System.IDisposable or global::System.IAsyncDisposable)");
    stringBuilder.AppendLine("      __commandDisposables.Add(instance);");
    stringBuilder.AppendLine("    return instance;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static T __TrackSession<T>(T instance) where T : class");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (instance is global::System.IDisposable or global::System.IAsyncDisposable)");
    stringBuilder.AppendLine("      __sessionDisposables.Add(instance);");
    stringBuilder.AppendLine("    return instance;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.ValueTask __DisposeTrackedAsync(global::System.Collections.Generic.List<object> items)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    for (int i = items.Count - 1; i >= 0; i--)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      object instance = items[i];");
    stringBuilder.AppendLine("      if (instance is global::System.IAsyncDisposable asyncDisposable)");
    stringBuilder.AppendLine("        await asyncDisposable.DisposeAsync().ConfigureAwait(false);");
    stringBuilder.AppendLine("      else if (instance is global::System.IDisposable disposable)");
    stringBuilder.AppendLine("        disposable.Dispose();");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    items.Clear();");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();

    ImmutableArray<ServiceDefinition> lateScoped =
    [
      .. replCommandServices.Where(eachServiceDefinition =>
        eachServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped &&
        ServiceScopeExpressions.IsPerRun(eachServiceDefinition, allServices))
    ];

    foreach (ServiceDefinition serviceDefinition in cachedProcessServices)
    {
      string fieldName = GetServiceFieldName(serviceDefinition.ImplementationTypeName);
      string constructed = ServiceScopeExpressions.Construct(serviceDefinition, allServices, ServiceResolveMode.ProcessInit);

      stringBuilder.AppendLine($"  private static {serviceDefinition.ImplementationTypeName} {ServiceScopeExpressions.ResolverName(fieldName)}()");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine($"    {serviceDefinition.ImplementationTypeName}? instance = {fieldName};");
      stringBuilder.AppendLine("    if (instance is not null)");
      stringBuilder.AppendLine("      return instance;");
      stringBuilder.AppendLine("    lock (__nuruInitLock)");
      stringBuilder.AppendLine($"      return {fieldName} ??= {constructed};");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
    }

    EmitScopeResolvers(stringBuilder, sessionServices, allServices, ServiceResolveMode.Session, ServiceScopeExpressions.SessionField);
    EmitScopeResolvers(stringBuilder, replCommandServices, allServices, ServiceResolveMode.Command, ServiceScopeExpressions.CommandField);

    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.ValueTask EndReplCommandServicesAsync()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    await __DisposeTrackedAsync(__commandDisposables).ConfigureAwait(false);");
    EmitNullAssignments(stringBuilder, replCommandServices, ServiceScopeExpressions.CommandField, "    ");
    stringBuilder.AppendLine("    __replCommandActive = false;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.ValueTask EndSingleRunServicesAsync()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    await __DisposeTrackedAsync(__commandDisposables).ConfigureAwait(false);");
    stringBuilder.AppendLine("    await __DisposeTrackedAsync(__sessionDisposables).ConfigureAwait(false);");
    EmitNullAssignments(stringBuilder, commandServices, ServiceScopeExpressions.CommandField, "    ");
    EmitNullAssignments(stringBuilder, sessionServices, ServiceScopeExpressions.SessionField, "    ");
    EmitNullAssignments(stringBuilder, lateScoped, ServiceScopeExpressions.CommandField, "    ");
    stringBuilder.AppendLine("    __replCommandActive = false;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.ValueTask EndReplSessionServicesAsync()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    await __DisposeTrackedAsync(__sessionDisposables).ConfigureAwait(false);");
    EmitNullAssignments(stringBuilder, sessionServices, ServiceScopeExpressions.SessionField, "    ");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitScopeResolvers
  (
    StringBuilder stringBuilder,
    ImmutableArray<ServiceDefinition> services,
    ImmutableArray<ServiceDefinition> allServices,
    ServiceResolveMode serviceResolveMode,
    Func<string, string> fieldName
  )
  {
    foreach (ServiceDefinition serviceDefinition in services)
    {
      string field = fieldName(serviceDefinition.ImplementationTypeName);
      string constructed = ServiceScopeExpressions.Construct(serviceDefinition, allServices, serviceResolveMode);
      stringBuilder.AppendLine($"  private static {serviceDefinition.ImplementationTypeName} {ServiceScopeExpressions.ResolverName(field)}() => {field} ??= {constructed};");
    }

    if (services.Length > 0)
      stringBuilder.AppendLine();
  }

  private static void EmitNullAssignments
  (
    StringBuilder stringBuilder,
    ImmutableArray<ServiceDefinition> services,
    Func<string, string> fieldName,
    string indent
  )
  {
    foreach (ServiceDefinition serviceDefinition in services)
      stringBuilder.AppendLine($"{indent}{fieldName(serviceDefinition.ImplementationTypeName)} = null;");
  }

  private static void EmitRuntimeDIInfrastructure(StringBuilder stringBuilder, ImmutableArray<AppModel> apps, string? generatedMediatorNamespace, ImmutableArray<HandlerDefinition> handlerFactories)
  {
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // RUNTIME DI INFRASTRUCTURE (UseMicrosoftDependencyInjection was called)");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // This enables full MS DI container support including:");
    stringBuilder.AppendLine("  // - Services with constructor dependencies (MS DI resolves automatically)");
    stringBuilder.AppendLine("  // - All service lifetimes (Singleton, Scoped, Transient)");
    stringBuilder.AppendLine("  // - Extension methods like AddLogging(), AddDbContext(), etc.");
    stringBuilder.AppendLine("  // Trade-off: Slightly slower startup (~2-10ms for ServiceProvider.Build())");
    stringBuilder.AppendLine();

    for (int appIndex = 0; appIndex < apps.Length; appIndex++)
    {
      AppModel appModel = apps[appIndex];
      if (!appModel.UseMicrosoftDependencyInjection)
        continue;

      string suffix = apps.Length > 1 ? $"_{appIndex}" : "";
      EquatableArray<string> bodiesEquatableArray = appModel.ConfigureServicesBodiesEquatableArray;

      for (int index = 0; index < bodiesEquatableArray.Length; index++)
      {
        stringBuilder.AppendLine("  /// <summary>");
        stringBuilder.AppendLine($"  /// User's ConfigureServices delegate for app {appIndex}, invoked at runtime.");
        stringBuilder.AppendLine("  /// This preserves extension method calls (AddLogging, AddDbContext, etc.).");
        stringBuilder.AppendLine("  /// </summary>");
        stringBuilder.AppendLine($"  private static void __ConfigureServices{suffix}_{index}(global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        stringBuilder.AppendLine($"  {bodiesEquatableArray[index]}");
        stringBuilder.AppendLine();
      }

      stringBuilder.AppendLine($"  private static global::System.IServiceProvider? __serviceProvider{suffix};");
      stringBuilder.AppendLine("  private sealed partial class __NuruCall");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine($"    public global::Microsoft.Extensions.DependencyInjection.IServiceScope? CommandScope{suffix};");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"  private static global::Microsoft.Extensions.DependencyInjection.IServiceScope? __commandScope{suffix} {{ get => __CurrentCall.CommandScope{suffix}; set => __CurrentCall.CommandScope{suffix} = value; }}");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"  private static global::System.IServiceProvider GetServiceProvider{suffix}(NuruApp app)");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine($"    if (__serviceProvider{suffix} is not null) return __serviceProvider{suffix};");
      stringBuilder.AppendLine("    lock (__nuruInitLock)");
      stringBuilder.AppendLine($"      return __serviceProvider{suffix} ?? BuildServiceProvider{suffix}(app);");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"  private static global::System.IServiceProvider BuildServiceProvider{suffix}(NuruApp app)");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine("    var services = new global::Microsoft.Extensions.DependencyInjection.ServiceCollection();");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("    // Register Nuru built-ins so they're available for user services");
      stringBuilder.AppendLine("    global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<global::TimeWarp.Terminal.ITerminal>(services, new global::TimeWarp.Nuru.NuruCallTerminal(app));");
      stringBuilder.AppendLine("    global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<NuruApp>(services, app);");
      stringBuilder.AppendLine();

      if (generatedMediatorNamespace is not null)
      {
        stringBuilder.AppendLine("    // Register the TimeWarp.Mediator source-generated IMediator / ISender / IPublisher");
        stringBuilder.AppendLine($"    {GeneratedMediatorDetector.RegistrationMethod(generatedMediatorNamespace)}(services);");
        EmitHandlerFactoryRegistrations(stringBuilder, handlerFactories, "    ");
        stringBuilder.AppendLine();
      }

      if (bodiesEquatableArray.Length > 0)
      {
        stringBuilder.AppendLine("    // Invoke user's ConfigureServices delegate at runtime");
        stringBuilder.AppendLine("    // This ensures extension methods (AddLogging, AddDbContext, etc.) work correctly");
        for (int index = 0; index < bodiesEquatableArray.Length; index++)
          stringBuilder.AppendLine($"    __ConfigureServices{suffix}_{index}(services);");
      }
      else if (appModel.ServicesEquatableArray.Length > 0)
      {
        stringBuilder.AppendLine("    // Services extracted from ConfigureServices at compile time");
        stringBuilder.AppendLine("    // MS DI handles constructor dependency resolution automatically");
        foreach (ServiceDefinition serviceDefinition in appModel.ServicesEquatableArray)
        {
          string owner = serviceDefinition.ServiceLifetime is ServiceLifetime.SessionScoped or ServiceLifetime.CommandScoped
            ? "global::TimeWarp.Nuru.NuruServiceCollectionExtensions"
            : "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";
          string methodName = serviceDefinition.ServiceLifetime switch
          {
            ServiceLifetime.Singleton => "AddSingleton",
            ServiceLifetime.Scoped => "AddScoped",
            ServiceLifetime.Transient => "AddTransient",
            ServiceLifetime.SessionScoped => "AddSessionScoped",
            ServiceLifetime.CommandScoped => "AddCommandScoped",
            _ => "AddSingleton"
          };

          if (serviceDefinition.ServiceTypeName == serviceDefinition.ImplementationTypeName)
          {
            stringBuilder.AppendLine($"    {owner}.{methodName}<{serviceDefinition.ImplementationTypeName}>(services);");
          }
          else
          {
            stringBuilder.AppendLine($"    {owner}.{methodName}<{serviceDefinition.ServiceTypeName}, {serviceDefinition.ImplementationTypeName}>(services);");
          }
        }
      }

      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"    __serviceProvider{suffix} = global::Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);");
      stringBuilder.AppendLine($"    return __serviceProvider{suffix};");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"  private static global::System.IServiceProvider GetResolutionProvider{suffix}(NuruApp app)");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine($"    if (__commandScope{suffix} is not null) return __commandScope{suffix}.ServiceProvider;");
      stringBuilder.AppendLine($"    return GetServiceProvider{suffix}(app);");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
    }
  }

  private static void EmitLoggingFactoryFields(StringBuilder stringBuilder, GeneratorModel generatorModel)
  {
    bool hasAnyLogging = generatorModel.AppsEquatableArray.Any(appModel => appModel.HasLogging);
    if (!hasAnyLogging)
      return;

    stringBuilder.AppendLine("  // Static LoggerFactory - AOT path: compile-time deterministic, zero runtime cost");

    for (int appIndex = 0; appIndex < generatorModel.AppsEquatableArray.Length; appIndex++)
    {
      AppModel appModel = generatorModel.AppsEquatableArray[appIndex];
      if (appModel.LoggingConfiguration is null)
        continue;

      string fieldName = GetLoggerFactoryFieldName(appIndex, generatorModel.AppsEquatableArray.Length);
      string lambdaBody = appModel.LoggingConfiguration.ConfigurationLambdaBody.TrimEnd();
      string paramName = appModel.LoggingConfiguration.LambdaParameterName;

      if (lambdaBody.Length > 0 && !lambdaBody.EndsWith(';', StringComparison.Ordinal))
        lambdaBody += ";";

      stringBuilder.AppendLine($"  private static readonly global::Microsoft.Extensions.Logging.ILoggerFactory {fieldName} =");
      stringBuilder.AppendLine($"    global::Microsoft.Extensions.Logging.LoggerFactory.Create({paramName} =>");
      stringBuilder.AppendLine("    {");

      if (lambdaBody.Length > 0)
        stringBuilder.AppendLine($"      {lambdaBody}");

      stringBuilder.AppendLine("    });");
    }

    stringBuilder.AppendLine();
  }

  private static void EmitHttpClientFields(StringBuilder stringBuilder, GeneratorModel generatorModel)
  {
    bool hasAny = generatorModel.AppsEquatableArray.Any(eachAppModel => eachAppModel.HasHttpClients);
    if (!hasAny)
      return;

    stringBuilder.AppendLine("  // Static HttpClient fields - AOT path: compile-time deterministic");

    foreach (AppModel appModel in generatorModel.AppsEquatableArray)
    {
      if (!appModel.HasHttpClients)
        continue;

      foreach (HttpClientConfiguration httpClientConfiguration in appModel.HttpClientConfigurationsEquatableArray)
      {
        if (httpClientConfiguration.ServiceTypeName is null)
          continue;

        string fieldName = GetHttpClientFieldName(httpClientConfiguration.ServiceTypeName);

        stringBuilder.AppendLine($"  private static readonly global::System.Net.Http.HttpClient {fieldName} = Create_{fieldName}();");
        stringBuilder.AppendLine($"  private static global::System.Net.Http.HttpClient Create_{fieldName}()");
        stringBuilder.AppendLine("  {");
        stringBuilder.AppendLine("    var client = new global::System.Net.Http.HttpClient();");

        if (httpClientConfiguration.ConfigurationLambdaBody is not null)
        {
          string lambdaBody = httpClientConfiguration.ConfigurationLambdaBody.TrimEnd();

          if (lambdaBody.StartsWith('{', StringComparison.Ordinal) && lambdaBody.EndsWith('}', StringComparison.Ordinal))
          {
            string inner = lambdaBody[1..^1].Trim();
            inner = inner.Replace(httpClientConfiguration.LambdaParameterName + ".", "client.", StringComparison.Ordinal);
            stringBuilder.AppendLine($"    {inner}");
          }
          else
          {
            string body = lambdaBody.Replace(httpClientConfiguration.LambdaParameterName + ".", "client.", StringComparison.Ordinal);
            if (!body.EndsWith(';', StringComparison.Ordinal))
              body += ";";
            stringBuilder.AppendLine($"    {body}");
          }
        }

        stringBuilder.AppendLine("    return client;");
        stringBuilder.AppendLine("  }");
        stringBuilder.AppendLine();
      }
    }
  }
}
