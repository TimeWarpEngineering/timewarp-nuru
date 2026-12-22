#region Purpose
// InterceptorEmitter partial: service fields, source-gen mediator and service initialization emission.
#endregion
#region Design
// The source-gen mediator container resolves a Handler with GetRequiredService. IOptions<T> is not
// a user registration there: each distinct IOptions<T> on a source-gen app's endpoint Handler
// constructor is AddTransient of the same configuration binding delegate parameters use.
// A runtime-DI app is left out of that list. Its container runs services.Configure<T>, and the
// factory's GetRequiredService finds that registration. Registering the convention binding in
// the runtime container would hide Configure, because a closed IOptions<T> beats AddOptions'
// open-generic TryAdd.
// - A Scoped service that injects a session or command service has no process field; it lives in the run's
//   command slot. REPL and isolated-call Scoped use a per-command field; non-REPL Scoped keeps the process
//   field otherwise.
// - Session and command state lives on a `__NuruCall`: the process one outside a call context (a CLI run, the
//   REPL), or the call's own for a daemon or MCP host call, so concurrent calls never share or dispose each
//   other's scope. Static properties keep the field names generated code uses.
// - Services are emitted topologically sorted (dependencies first). Framework service fields are collected
//   from all services including Transient, because Transient services are instantiated inline but still need
//   them.
// - Service fields are built on first read by their `__Resolve` accessor, so a call that never reaches a
//   service (a built-in, a parse error, a forwarded route) never constructs it.
// - The mediator container is rebuilt per app and the logger factory is read per resolve, so it uses the
//   running app's factory.
// - EnsureServicesInitialized compares the app instance rather than a boolean flag so multiple app instances
//   in one process (CI multi-mode tests) work. A new app clears the previous app's singletons and
//   process-scoped services, and concurrent first calls (a daemon or MCP host) must not set up an app twice.
// - EnsureServicesInitialized receives the running app's own logger factory (see GetLoggerFactorySource) and
//   a null `configuration` when the app reads none (see ResolveBlankConfiguration). A service's ILogger<T> or
//   ILoggerFactory comes from the AddLogging or telemetry factory, like a handler's or behavior's, and reads
//   the running app's factory so a second app never logs through the first app's.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private static void EmitServiceFields(StringBuilder stringBuilder, IEnumerable<ServiceDefinition> services, bool requiresMediator, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, ImmutableArray<BehaviorDefinition> behaviors, ImmutableArray<ServiceDefinition> behaviorServices, ImmutableArray<HandlerDefinition> handlerFactories, ImmutableArray<ParameterBinding> endpointOptionsBindings)
  {
    ImmutableArray<ServiceDefinition> allServices = [.. services];

    HashSet<string> frameworkServiceTypes = CollectFrameworkServiceTypes(allServices);

    ServiceDefinition[] processServices =
    [
      .. allServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime is ServiceLifetime.Singleton or ServiceLifetime.Scoped)
        .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
    ];

    ServiceDefinition[] sessionServices =
    [
      .. allServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.SessionScoped)
        .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
    ];

    ServiceDefinition[] commandServices =
    [
      .. allServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.CommandScoped)
        .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
    ];

    ImmutableArray<ServiceDefinition> sortedProcessServices =
      DependencyGraphBuilder.TopologicalSort([.. processServices]);

    ImmutableArray<ServiceDefinition> cachedProcessServices =
    [
      .. sortedProcessServices.Where(eachServiceDefinition => !ServiceScopeExpressions.IsPerRun(eachServiceDefinition, allServices))
    ];

    stringBuilder.AppendLine("  // Static service fields, built on first read by their __Resolve accessors");

    stringBuilder.AppendLine("  private static global::TimeWarp.Terminal.ITerminal? __fw_ITerminal;");
    stringBuilder.AppendLine("  private static global::TimeWarp.Nuru.NuruApp? __fw_NuruApp;");

    HashSet<string> frameworkFieldNames = [with(StringComparer.Ordinal), "__fw_ITerminal", "__fw_NuruApp"];
    foreach (string frameworkType in frameworkServiceTypes)
    {
      string fieldName = FrameworkServices.GetFieldName(frameworkType);
      if (!frameworkFieldNames.Add(fieldName))
        continue;

      stringBuilder.AppendLine($"  private static {frameworkType}? {fieldName};");
    }

    if (loggerFactoryFieldName is not null)
      stringBuilder.AppendLine($"  private static global::Microsoft.Extensions.Logging.ILoggerFactory? {loggerFactoryFieldName};");

    foreach (ServiceDefinition serviceDefinition in cachedProcessServices)
    {
      string fieldName = GetServiceFieldName(serviceDefinition.ImplementationTypeName);
      stringBuilder.AppendLine(
        $"  private static {serviceDefinition.ImplementationTypeName}? {fieldName};");
    }

    List<(string TypeName, string Name)> callFields =
    [
      .. sessionServices.Select(static eachServiceDefinition => (eachServiceDefinition.ImplementationTypeName, ServiceScopeExpressions.SessionField(eachServiceDefinition.ImplementationTypeName))),
      .. commandServices.Select(static eachServiceDefinition => (eachServiceDefinition.ImplementationTypeName, ServiceScopeExpressions.CommandField(eachServiceDefinition.ImplementationTypeName))),
      .. sortedProcessServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped)
        .Select(static eachServiceDefinition => (eachServiceDefinition.ImplementationTypeName, ServiceScopeExpressions.CommandField(eachServiceDefinition.ImplementationTypeName)))
    ];

    stringBuilder.AppendLine("  private sealed partial class __NuruCall");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    public bool ReplCommandActive;");
    stringBuilder.AppendLine("    public readonly global::System.Collections.Generic.List<object> CommandDisposables = new();");
    stringBuilder.AppendLine("    public readonly global::System.Collections.Generic.List<object> SessionDisposables = new();");
    foreach ((string typeName, string name) in callFields)
      stringBuilder.AppendLine($"    public {typeName}? {name};");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static readonly __NuruCall __nuruProcessCall = new();");
    stringBuilder.AppendLine("  private static readonly global::System.Threading.AsyncLocal<__NuruCall?> __nuruCall = new();");
    stringBuilder.AppendLine("  private static readonly global::System.Threading.Lock __nuruInitLock = new();");
    stringBuilder.AppendLine("  private static __NuruCall __CurrentCall => __nuruCall.Value ?? __nuruProcessCall;");
    foreach ((string typeName, string name) in callFields)
      stringBuilder.AppendLine($"  private static {typeName}? {name} {{ get => __CurrentCall.{name}; set => __CurrentCall.{name} = value; }}");

    stringBuilder.AppendLine("  private static bool __replCommandActive { get => __CurrentCall.ReplCommandActive; set => __CurrentCall.ReplCommandActive = value; }");
    stringBuilder.AppendLine("  private static global::System.Collections.Generic.List<object> __commandDisposables => __CurrentCall.CommandDisposables;");
    stringBuilder.AppendLine("  private static global::System.Collections.Generic.List<object> __sessionDisposables => __CurrentCall.SessionDisposables;");

    stringBuilder.AppendLine();

    EmitEnsureServicesInitialized(stringBuilder, cachedProcessServices, frameworkServiceTypes, requiresMediator, loggerFactoryFieldName, behaviors, behaviorServices);
    EmitSourceGenScopeMethods(stringBuilder, allServices, cachedProcessServices);

    if (requiresMediator)
      EmitSourceGenMediator(stringBuilder, allServices, generatedMediatorNamespace, loggerFactoryFieldName, httpClientConfigurations, handlerFactories, endpointOptionsBindings);
  }

  private static void EmitSourceGenMediator(StringBuilder stringBuilder, ImmutableArray<ServiceDefinition> allServices, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, ImmutableArray<HandlerDefinition> handlerFactories = default, ImmutableArray<ParameterBinding> endpointOptionsBindings = default)
  {
    const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";

    stringBuilder.AppendLine("  // Source-gen DI: ISender / IPublisher / IMediator from the TimeWarp.Mediator generated mediator");
    stringBuilder.AppendLine("  private static global::Microsoft.Extensions.Configuration.IConfigurationRoot? __mediatorConfiguration;");
    stringBuilder.AppendLine("  private static global::System.IServiceProvider? __mediatorServiceProvider;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static global::TimeWarp.Mediator.IMediator __GetMediator()");
    stringBuilder.AppendLine("  {");

    if (generatedMediatorNamespace is null)
    {
      stringBuilder.AppendLine("    throw new global::System.InvalidOperationException(\"The TimeWarp.Mediator generated mediator is not available in this compilation.\");");
      stringBuilder.AppendLine("  }");
      stringBuilder.AppendLine();
      return;
    }

    stringBuilder.AppendLine("    if (__mediatorServiceProvider is null)");
    stringBuilder.AppendLine("    lock (__nuruInitLock)");
    stringBuilder.AppendLine("    if (__mediatorServiceProvider is null)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      var services = new global::Microsoft.Extensions.DependencyInjection.ServiceCollection();");
    stringBuilder.AppendLine($"      {Sce}.AddTransient<global::TimeWarp.Terminal.ITerminal>(services, static _ => __fw_ITerminal!);");
    stringBuilder.AppendLine($"      {Sce}.AddTransient<global::TimeWarp.Nuru.NuruApp>(services, static _ => __fw_NuruApp!);");
    stringBuilder.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Configuration.IConfigurationRoot>(services, static _ => __mediatorConfiguration!);");
    stringBuilder.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Configuration.IConfiguration>(services, static _ => __mediatorConfiguration!);");

    string loggerFactoryExpression = LoggerExpressions.Resolve("global::Microsoft.Extensions.Logging.ILoggerFactory", loggerFactoryFieldName);
    stringBuilder.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Logging.ILoggerFactory>(services, static _ => {loggerFactoryExpression});");
    stringBuilder.AppendLine($"      {Sce}.AddSingleton(services, typeof(global::Microsoft.Extensions.Logging.ILogger<>), typeof(global::Microsoft.Extensions.Logging.Logger<>));");

    foreach (ServiceDefinition serviceDefinition in allServices.DistinctBy(eachServiceDefinition => eachServiceDefinition.ServiceTypeName))
    {
      string factory = serviceDefinition.ServiceLifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(serviceDefinition, allServices, ServiceResolveMode.Command)
        : ServiceScopeExpressions.Read(serviceDefinition, allServices, ServiceResolveMode.Command);
      stringBuilder.AppendLine($"      {Sce}.AddTransient<{serviceDefinition.ServiceTypeName}>(services, static _ => {factory});");
    }

    if (!httpClientConfigurations.IsDefaultOrEmpty)
    {
      foreach (HttpClientConfiguration httpClientConfiguration in httpClientConfigurations)
      {
        if (httpClientConfiguration.ServiceTypeName is null || httpClientConfiguration.ImplementationTypeName is null)
          continue;

        string httpClientField = GetHttpClientFieldName(httpClientConfiguration.ServiceTypeName);
        stringBuilder.AppendLine($"      {Sce}.AddTransient<{httpClientConfiguration.ServiceTypeName}>(services, static _ => new {httpClientConfiguration.ImplementationTypeName}({httpClientField}));");
      }
    }

    EmitEndpointOptionsRegistrations(stringBuilder, endpointOptionsBindings, "      ");
    stringBuilder.AppendLine($"      {GeneratedMediatorDetector.RegistrationMethod(generatedMediatorNamespace)}(services);");
    if (!handlerFactories.IsDefaultOrEmpty)
      EmitHandlerFactoryRegistrations(stringBuilder, handlerFactories, "      ");
    stringBuilder.AppendLine("      __mediatorServiceProvider = global::Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    return global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<global::TimeWarp.Mediator.IMediator>(__mediatorServiceProvider);");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitEndpointOptionsRegistrations(
    StringBuilder stringBuilder,
    ImmutableArray<ParameterBinding> bindings,
    string indent)
  {
    if (bindings.IsDefaultOrEmpty)
      return;

    const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";
    const string Resolve = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService";

    foreach (ParameterBinding parameterBinding in bindings)
    {
      if (!ServiceResolverEmitter.TryDescribeBoundOptions(parameterBinding, out string innerTypeName, out string sectionKey))
        continue;

      string bodyIndent = indent + "  ";
      stringBuilder.AppendLine($"{indent}{Sce}.AddTransient<{parameterBinding.ParameterTypeName}>(services, static sp =>");
      stringBuilder.AppendLine($"{indent}{{");
      stringBuilder.AppendLine($"{bodyIndent}global::Microsoft.Extensions.Configuration.IConfiguration configuration = {Resolve}<global::Microsoft.Extensions.Configuration.IConfiguration>(sp);");
      ServiceResolverEmitter.EmitOptionsBinding(
        stringBuilder,
        parameterBinding.ParameterTypeName,
        innerTypeName,
        "__resolved",
        sectionKey,
        parameterBinding.ValidatorTypeName,
        bodyIndent);
      stringBuilder.AppendLine($"{bodyIndent}return __resolved;");
      stringBuilder.AppendLine($"{indent}}});");
    }
  }

  private static HashSet<string> CollectFrameworkServiceTypes(ImmutableArray<ServiceDefinition> services)
  {
    HashSet<string> frameworkTypes = [with(StringComparer.Ordinal)];

    foreach (ServiceDefinition serviceDefinition in services)
    {
      if (!serviceDefinition.ConstructorParametersEquatableArray.IsDefaultOrEmpty)
      {
        foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
        {
          if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
          {
            frameworkTypes.Add(constructorParameter.TypeName);
          }
        }
      }

      if (!serviceDefinition.ConstructorDependencyTypesEquatableArray.IsDefaultOrEmpty)
      {
        foreach (string depType in serviceDefinition.ConstructorDependencyTypesEquatableArray)
        {
          if (FrameworkServices.IsFrameworkServiceType(depType))
          {
            frameworkTypes.Add(depType);
          }
        }
      }
    }

    return frameworkTypes;
  }

  private static void EmitEnsureServicesInitialized(StringBuilder stringBuilder, ImmutableArray<ServiceDefinition> sortedServices, HashSet<string> frameworkServiceTypes, bool requiresMediator, string? loggerFactoryFieldName, ImmutableArray<BehaviorDefinition> behaviors, ImmutableArray<ServiceDefinition> behaviorServices)
  {
    string loggerFactoryParameter = loggerFactoryFieldName is null
      ? ""
      : ", global::Microsoft.Extensions.Logging.ILoggerFactory? loggerFactory";
    string loggerFactoryArgument = loggerFactoryFieldName is null ? "" : ", loggerFactory";

    stringBuilder.AppendLine($"  private static void EnsureServicesInitialized(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter})");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    lock (__nuruInitLock)");
    stringBuilder.AppendLine($"      EnsureServicesInitializedLocked(app, configuration{loggerFactoryArgument});");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static void EnsureServicesInitializedLocked(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter})");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    if (__fw_NuruApp == app)");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine();
    if (loggerFactoryFieldName is not null)
    {
      stringBuilder.AppendLine("    // Logging: the running app's factory, or null (NullLogger) when it configures none");
      stringBuilder.AppendLine($"    {loggerFactoryFieldName} = loggerFactory;");
    }

    stringBuilder.AppendLine("    // Framework services");
    stringBuilder.AppendLine("    __fw_NuruApp = app;");
    stringBuilder.AppendLine("    __fw_ITerminal = new global::TimeWarp.Nuru.NuruCallTerminal(app);");
    if (requiresMediator)
    {
      stringBuilder.AppendLine("    __mediatorConfiguration = configuration;");
      stringBuilder.AppendLine("    __mediatorServiceProvider = null;");
    }

    HashSet<string> frameworkFieldNames = [with(StringComparer.Ordinal), "__fw_ITerminal", "__fw_NuruApp"];
    foreach (string frameworkType in frameworkServiceTypes)
    {
      string fieldName = FrameworkServices.GetFieldName(frameworkType);
      if (!frameworkFieldNames.Add(fieldName))
        continue;

      string initExpr = LoggerExpressions.IsLoggingServiceType(frameworkType)
        ? LoggerExpressions.Resolve(frameworkType, loggerFactoryFieldName)
        : FrameworkServices.GetInitExpression(frameworkType);
      if (initExpr == "configuration")
        initExpr = "configuration ?? new global::Microsoft.Extensions.Configuration.ConfigurationBuilder().Build()";

      stringBuilder.AppendLine($"    {fieldName} = {initExpr};");
    }

    stringBuilder.AppendLine();

    stringBuilder.AppendLine("    // User services: built on first read; a new app drops the previous app's instances");
    foreach (ServiceDefinition serviceDefinition in sortedServices)
      stringBuilder.AppendLine($"    {GetServiceFieldName(serviceDefinition.ImplementationTypeName)} = null;");

    BehaviorEmitter.EmitLoggingBehaviorResets(stringBuilder, behaviors, behaviorServices, loggerFactoryFieldName);

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }
}
