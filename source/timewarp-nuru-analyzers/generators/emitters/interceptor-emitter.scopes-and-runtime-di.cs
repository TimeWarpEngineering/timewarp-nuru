#region Purpose
// InterceptorEmitter partial: scope helpers, runtime DI infrastructure, logging and HttpClient fields.
#endregion

#region Design
// - App instances (singletons, non-REPL Scoped) take the init lock so concurrent served calls build one.
//   Scoped fields belong to the call (`__NuruCall`) and need no lock; the command scope likewise
//   belongs to the call, so concurrent served calls each have one.
// - Runtime DI emits per app a static __ConfigureServices (from the lambda body when available, else from
//   registrations extracted at compile time) and GetServiceProvider. A service whose type equals its
//   implementation type uses the single type parameter form.
// - A per-app LoggerFactory is emitted only for explicit AddLogging(); telemetry uses the runtime
//   `app.TelemetryLoggerFactory`. AddLogging() with no configure delegate yields a factory with no providers.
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
    ImmutableArray<ServiceDefinition> cachedProcessServices,
    ServiceResolver serviceResolver
  )
  {
    ImmutableArray<ServiceDefinition> replCommandServices =
    [
      .. allServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped)
        .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
    ];

    stringBuilder.AppendLine("  private static T __TrackCommand<T>(T instance) where T : class");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (instance is global::System.IDisposable or global::System.IAsyncDisposable)");
    stringBuilder.AppendLine("      __commandDisposables.Add(instance);");
    stringBuilder.AppendLine("    return instance;");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    foreach (ServiceDefinition serviceDefinition in cachedProcessServices)
    {
      string fieldName = GetServiceFieldName(serviceDefinition.ImplementationTypeName);
      string constructed = ServiceScopeExpressions.Construct(serviceDefinition, serviceResolver, ServiceResolveMode.ProcessInit);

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

    EmitScopeResolvers(stringBuilder, replCommandServices, serviceResolver, ServiceResolveMode.Command, ServiceScopeExpressions.CommandField);

    stringBuilder.AppendLine("  private static global::System.Threading.Tasks.ValueTask EndCommandServicesAsync()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    var items = __commandDisposables.ToArray();");
    stringBuilder.AppendLine("    __commandDisposables.Clear();");
    EmitNullAssignments(stringBuilder, replCommandServices, ServiceScopeExpressions.CommandField, "    ");
    stringBuilder.AppendLine("    __replCommandActive = false;");
    stringBuilder.AppendLine("    return DisposeServicesAsync(items);");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine("  private static async global::System.Threading.Tasks.ValueTask DisposeServicesAsync(object[] items)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    global::System.Collections.Generic.List<global::System.Exception>? errors = null;");
    stringBuilder.AppendLine("    for (int i = items.Length - 1; i >= 0; i--)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      try");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        if (items[i] is global::System.IAsyncDisposable asyncDisposable)");
    stringBuilder.AppendLine("          await asyncDisposable.DisposeAsync().ConfigureAwait(false);");
    stringBuilder.AppendLine("        else if (items[i] is global::System.IDisposable disposable)");
    stringBuilder.AppendLine("          disposable.Dispose();");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("      catch (global::System.Exception error)");
    stringBuilder.AppendLine("      {");
    stringBuilder.AppendLine("        (errors ??= new()).Add(error);");
    stringBuilder.AppendLine("      }");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    if (errors is not null) throw new global::System.AggregateException(errors);");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitScopeResolvers
  (
    StringBuilder stringBuilder,
    ImmutableArray<ServiceDefinition> services,
    ServiceResolver serviceResolver,
    ServiceResolveMode serviceResolveMode,
    Func<string, string> fieldName
  )
  {
    foreach (ServiceDefinition serviceDefinition in services)
    {
      string field = fieldName(serviceDefinition.ImplementationTypeName);
      string constructed = ServiceScopeExpressions.Construct(serviceDefinition, serviceResolver, serviceResolveMode);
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

      EmitAppField(stringBuilder, "global::System.IServiceProvider", $"__serviceProvider{suffix}");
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
          const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";
          string methodName = serviceDefinition.ServiceLifetime switch
          {
            ServiceLifetime.Singleton => "AddSingleton",
            ServiceLifetime.Scoped => "AddScoped",
            ServiceLifetime.Transient => "AddTransient",
            _ => "AddSingleton"
          };

          if (serviceDefinition.ServiceTypeName == serviceDefinition.ImplementationTypeName)
          {
            stringBuilder.AppendLine($"    {Sce}.{methodName}<{serviceDefinition.ImplementationTypeName}>(services);");
          }
          else
          {
            stringBuilder.AppendLine($"    {Sce}.{methodName}<{serviceDefinition.ServiceTypeName}, {serviceDefinition.ImplementationTypeName}>(services);");
          }
        }
      }

      stringBuilder.AppendLine();
      stringBuilder.AppendLine($"    __serviceProvider{suffix} = __State.Own(global::Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services));");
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

      stringBuilder.AppendLine($"  private sealed partial class __AppState {{ public global::Microsoft.Extensions.Logging.ILoggerFactory? {fieldName}; }}");
      stringBuilder.AppendLine($"  private static global::Microsoft.Extensions.Logging.ILoggerFactory {fieldName}");
      stringBuilder.AppendLine("  {");
      stringBuilder.AppendLine("    get");
      stringBuilder.AppendLine("    {");
      stringBuilder.AppendLine("      lock (__nuruInitLock)");
      stringBuilder.AppendLine($"        return __State.{fieldName} ??= __State.Own(Create{fieldName}());");
      stringBuilder.AppendLine("    }");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine($"  private static global::Microsoft.Extensions.Logging.ILoggerFactory Create{fieldName}() =>");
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

    HashSet<string> emittedFields = [];
    foreach (AppModel appModel in generatorModel.AppsEquatableArray)
    {
      if (!appModel.HasHttpClients)
        continue;

      foreach (HttpClientConfiguration httpClientConfiguration in appModel.HttpClientConfigurationsEquatableArray)
      {
        if (httpClientConfiguration.ServiceTypeName is null)
          continue;

        string fieldName = GetHttpClientFieldName(httpClientConfiguration.ServiceTypeName);

        if (!emittedFields.Add(fieldName))
          continue;

        string clientName = httpClientConfiguration.LambdaParameterName;
        stringBuilder.AppendLine($"  private static readonly global::System.Net.Http.HttpClient {fieldName} = Create_{fieldName}();");
        stringBuilder.AppendLine($"  private static global::System.Net.Http.HttpClient Create_{fieldName}()");
        stringBuilder.AppendLine("  {");
        stringBuilder.AppendLine($"    var {clientName} = new global::System.Net.Http.HttpClient();");

        if (httpClientConfiguration.ConfigurationLambdaBody is { } body)
        {
          string lambdaBody = body.TrimEnd();
          if (!lambdaBody.StartsWith('{', StringComparison.Ordinal) && !lambdaBody.EndsWith(';', StringComparison.Ordinal))
            lambdaBody += ";";

          stringBuilder.AppendLine($"    {lambdaBody}");
        }

        stringBuilder.AppendLine($"    return {clientName};");
        stringBuilder.AppendLine("  }");
        stringBuilder.AppendLine();
      }
    }
  }
}
