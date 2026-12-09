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
  private static void EmitServiceFields(StringBuilder sb, IEnumerable<ServiceDefinition> services, bool requiresMediator, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, ImmutableArray<BehaviorDefinition> behaviors, ImmutableArray<ServiceDefinition> behaviorServices, ImmutableArray<HandlerDefinition> handlerFactories, ImmutableArray<ParameterBinding> endpointOptionsBindings)
  {
    ImmutableArray<ServiceDefinition> allServices = [.. services];

    HashSet<string> frameworkServiceTypes = CollectFrameworkServiceTypes(allServices);

    ServiceDefinition[] processServices =
    [
      .. allServices
        .Where(static service => service.Lifetime is ServiceLifetime.Singleton or ServiceLifetime.Scoped)
        .DistinctBy(static service => service.ImplementationTypeName)
    ];

    ServiceDefinition[] sessionServices =
    [
      .. allServices
        .Where(static service => service.Lifetime == ServiceLifetime.SessionScoped)
        .DistinctBy(static service => service.ImplementationTypeName)
    ];

    ServiceDefinition[] commandServices =
    [
      .. allServices
        .Where(static service => service.Lifetime == ServiceLifetime.CommandScoped)
        .DistinctBy(static service => service.ImplementationTypeName)
    ];

    ImmutableArray<ServiceDefinition> sortedProcessServices =
      DependencyGraphBuilder.TopologicalSort([.. processServices]);

    ImmutableArray<ServiceDefinition> cachedProcessServices =
    [
      .. sortedProcessServices.Where(service => !ServiceScopeExpressions.IsPerRun(service, allServices))
    ];

    sb.AppendLine("  // Static service fields, built on first read by their __Resolve accessors");

    sb.AppendLine("  private static global::TimeWarp.Terminal.ITerminal? __fw_ITerminal;");
    sb.AppendLine("  private static global::TimeWarp.Nuru.NuruApp? __fw_NuruApp;");

    HashSet<string> frameworkFieldNames = [with(StringComparer.Ordinal), "__fw_ITerminal", "__fw_NuruApp"];
    foreach (string frameworkType in frameworkServiceTypes)
    {
      string fieldName = FrameworkServices.GetFieldName(frameworkType);
      if (!frameworkFieldNames.Add(fieldName))
        continue;

      sb.AppendLine($"  private static {frameworkType}? {fieldName};");
    }

    if (loggerFactoryFieldName is not null)
      sb.AppendLine($"  private static global::Microsoft.Extensions.Logging.ILoggerFactory? {loggerFactoryFieldName};");

    foreach (ServiceDefinition service in cachedProcessServices)
    {
      string fieldName = GetServiceFieldName(service.ImplementationTypeName);
      sb.AppendLine(
        $"  private static {service.ImplementationTypeName}? {fieldName};");
    }

    List<(string TypeName, string Name)> callFields =
    [
      .. sessionServices.Select(static service => (service.ImplementationTypeName, ServiceScopeExpressions.SessionField(service.ImplementationTypeName))),
      .. commandServices.Select(static service => (service.ImplementationTypeName, ServiceScopeExpressions.CommandField(service.ImplementationTypeName))),
      .. sortedProcessServices
        .Where(static service => service.Lifetime == ServiceLifetime.Scoped)
        .Select(static service => (service.ImplementationTypeName, ServiceScopeExpressions.CommandField(service.ImplementationTypeName)))
    ];

    sb.AppendLine("  private sealed partial class __NuruCall");
    sb.AppendLine("  {");
    sb.AppendLine("    public bool ReplCommandActive;");
    sb.AppendLine("    public readonly global::System.Collections.Generic.List<object> CommandDisposables = new();");
    sb.AppendLine("    public readonly global::System.Collections.Generic.List<object> SessionDisposables = new();");
    foreach ((string typeName, string name) in callFields)
      sb.AppendLine($"    public {typeName}? {name};");
    sb.AppendLine("  }");
    sb.AppendLine();
    sb.AppendLine("  private static readonly __NuruCall __nuruProcessCall = new();");
    sb.AppendLine("  private static readonly global::System.Threading.AsyncLocal<__NuruCall?> __nuruCall = new();");
    sb.AppendLine("  private static readonly global::System.Threading.Lock __nuruInitLock = new();");
    sb.AppendLine("  private static __NuruCall __CurrentCall => __nuruCall.Value ?? __nuruProcessCall;");
    foreach ((string typeName, string name) in callFields)
      sb.AppendLine($"  private static {typeName}? {name} {{ get => __CurrentCall.{name}; set => __CurrentCall.{name} = value; }}");

    sb.AppendLine("  private static bool __replCommandActive { get => __CurrentCall.ReplCommandActive; set => __CurrentCall.ReplCommandActive = value; }");
    sb.AppendLine("  private static global::System.Collections.Generic.List<object> __commandDisposables => __CurrentCall.CommandDisposables;");
    sb.AppendLine("  private static global::System.Collections.Generic.List<object> __sessionDisposables => __CurrentCall.SessionDisposables;");

    sb.AppendLine();

    EmitEnsureServicesInitialized(sb, cachedProcessServices, frameworkServiceTypes, requiresMediator, loggerFactoryFieldName, behaviors, behaviorServices);
    EmitSourceGenScopeMethods(sb, allServices, cachedProcessServices);

    if (requiresMediator)
      EmitSourceGenMediator(sb, allServices, generatedMediatorNamespace, loggerFactoryFieldName, httpClientConfigurations, handlerFactories, endpointOptionsBindings);
  }

  private static void EmitSourceGenMediator(StringBuilder sb, ImmutableArray<ServiceDefinition> allServices, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, ImmutableArray<HandlerDefinition> handlerFactories = default, ImmutableArray<ParameterBinding> endpointOptionsBindings = default)
  {
    const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";

    sb.AppendLine("  // Source-gen DI: ISender / IPublisher / IMediator from the TimeWarp.Mediator generated mediator");
    sb.AppendLine("  private static global::Microsoft.Extensions.Configuration.IConfigurationRoot? __mediatorConfiguration;");
    sb.AppendLine("  private static global::System.IServiceProvider? __mediatorServiceProvider;");
    sb.AppendLine();
    sb.AppendLine("  private static global::TimeWarp.Mediator.IMediator __GetMediator()");
    sb.AppendLine("  {");

    if (generatedMediatorNamespace is null)
    {
      sb.AppendLine("    throw new global::System.InvalidOperationException(\"The TimeWarp.Mediator generated mediator is not available in this compilation.\");");
      sb.AppendLine("  }");
      sb.AppendLine();
      return;
    }

    sb.AppendLine("    if (__mediatorServiceProvider is null)");
    sb.AppendLine("    lock (__nuruInitLock)");
    sb.AppendLine("    if (__mediatorServiceProvider is null)");
    sb.AppendLine("    {");
    sb.AppendLine("      var services = new global::Microsoft.Extensions.DependencyInjection.ServiceCollection();");
    sb.AppendLine($"      {Sce}.AddTransient<global::TimeWarp.Terminal.ITerminal>(services, static _ => __fw_ITerminal!);");
    sb.AppendLine($"      {Sce}.AddTransient<global::TimeWarp.Nuru.NuruApp>(services, static _ => __fw_NuruApp!);");
    sb.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Configuration.IConfigurationRoot>(services, static _ => __mediatorConfiguration!);");
    sb.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Configuration.IConfiguration>(services, static _ => __mediatorConfiguration!);");

    string loggerFactoryExpression = LoggerExpressions.Resolve("global::Microsoft.Extensions.Logging.ILoggerFactory", loggerFactoryFieldName);
    sb.AppendLine($"      {Sce}.AddTransient<global::Microsoft.Extensions.Logging.ILoggerFactory>(services, static _ => {loggerFactoryExpression});");
    sb.AppendLine($"      {Sce}.AddSingleton(services, typeof(global::Microsoft.Extensions.Logging.ILogger<>), typeof(global::Microsoft.Extensions.Logging.Logger<>));");

    foreach (ServiceDefinition service in allServices.DistinctBy(s => s.ServiceTypeName))
    {
      string factory = service.Lifetime == ServiceLifetime.Transient
        ? ServiceScopeExpressions.Construct(service, allServices, ServiceResolveMode.Command)
        : ServiceScopeExpressions.Read(service, allServices, ServiceResolveMode.Command);
      sb.AppendLine($"      {Sce}.AddTransient<{service.ServiceTypeName}>(services, static _ => {factory});");
    }

    if (!httpClientConfigurations.IsDefaultOrEmpty)
    {
      foreach (HttpClientConfiguration config in httpClientConfigurations)
      {
        if (config.ServiceTypeName is null || config.ImplementationTypeName is null)
          continue;

        string httpClientField = GetHttpClientFieldName(config.ServiceTypeName);
        sb.AppendLine($"      {Sce}.AddTransient<{config.ServiceTypeName}>(services, static _ => new {config.ImplementationTypeName}({httpClientField}));");
      }
    }

    EmitEndpointOptionsRegistrations(sb, endpointOptionsBindings, "      ");
    sb.AppendLine($"      {GeneratedMediatorDetector.RegistrationMethod(generatedMediatorNamespace)}(services);");
    if (!handlerFactories.IsDefaultOrEmpty)
      EmitHandlerFactoryRegistrations(sb, handlerFactories, "      ");
    sb.AppendLine("      __mediatorServiceProvider = global::Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);");
    sb.AppendLine("    }");
    sb.AppendLine();
    sb.AppendLine("    return global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<global::TimeWarp.Mediator.IMediator>(__mediatorServiceProvider);");
    sb.AppendLine("  }");
    sb.AppendLine();
  }

  private static void EmitEndpointOptionsRegistrations(
    StringBuilder sb,
    ImmutableArray<ParameterBinding> bindings,
    string indent)
  {
    if (bindings.IsDefaultOrEmpty)
      return;

    const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";
    const string Resolve = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService";

    foreach (ParameterBinding binding in bindings)
    {
      if (!ServiceResolverEmitter.TryDescribeBoundOptions(binding, out string innerTypeName, out string sectionKey))
        continue;

      string bodyIndent = indent + "  ";
      sb.AppendLine($"{indent}{Sce}.AddTransient<{binding.ParameterTypeName}>(services, static sp =>");
      sb.AppendLine($"{indent}{{");
      sb.AppendLine($"{bodyIndent}global::Microsoft.Extensions.Configuration.IConfiguration configuration = {Resolve}<global::Microsoft.Extensions.Configuration.IConfiguration>(sp);");
      ServiceResolverEmitter.EmitOptionsBinding(
        sb,
        binding.ParameterTypeName,
        innerTypeName,
        "__resolved",
        sectionKey,
        binding.ValidatorTypeName,
        bodyIndent);
      sb.AppendLine($"{bodyIndent}return __resolved;");
      sb.AppendLine($"{indent}}});");
    }
  }

  private static HashSet<string> CollectFrameworkServiceTypes(ImmutableArray<ServiceDefinition> services)
  {
    HashSet<string> frameworkTypes = [with(StringComparer.Ordinal)];

    foreach (ServiceDefinition service in services)
    {
      if (!service.ConstructorParameters.IsDefaultOrEmpty)
      {
        foreach (ConstructorParameter param in service.ConstructorParameters)
        {
          if (FrameworkServices.IsFrameworkServiceType(param.TypeName))
          {
            frameworkTypes.Add(param.TypeName);
          }
        }
      }

      if (!service.ConstructorDependencyTypes.IsDefaultOrEmpty)
      {
        foreach (string depType in service.ConstructorDependencyTypes)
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

  private static void EmitEnsureServicesInitialized(StringBuilder sb, ImmutableArray<ServiceDefinition> sortedServices, HashSet<string> frameworkServiceTypes, bool requiresMediator, string? loggerFactoryFieldName, ImmutableArray<BehaviorDefinition> behaviors, ImmutableArray<ServiceDefinition> behaviorServices)
  {
    string loggerFactoryParameter = loggerFactoryFieldName is null
      ? ""
      : ", global::Microsoft.Extensions.Logging.ILoggerFactory? loggerFactory";
    string loggerFactoryArgument = loggerFactoryFieldName is null ? "" : ", loggerFactory";

    sb.AppendLine($"  private static void EnsureServicesInitialized(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter})");
    sb.AppendLine("  {");
    sb.AppendLine("    lock (__nuruInitLock)");
    sb.AppendLine($"      EnsureServicesInitializedLocked(app, configuration{loggerFactoryArgument});");
    sb.AppendLine("  }");
    sb.AppendLine();
    sb.AppendLine($"  private static void EnsureServicesInitializedLocked(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter})");
    sb.AppendLine("  {");
    sb.AppendLine("    if (__fw_NuruApp == app)");
    sb.AppendLine("      return;");
    sb.AppendLine();
    if (loggerFactoryFieldName is not null)
    {
      sb.AppendLine("    // Logging: the running app's factory, or null (NullLogger) when it configures none");
      sb.AppendLine($"    {loggerFactoryFieldName} = loggerFactory;");
    }

    sb.AppendLine("    // Framework services");
    sb.AppendLine("    __fw_NuruApp = app;");
    sb.AppendLine("    __fw_ITerminal = new global::TimeWarp.Nuru.NuruCallTerminal(app);");
    if (requiresMediator)
    {
      sb.AppendLine("    __mediatorConfiguration = configuration;");
      sb.AppendLine("    __mediatorServiceProvider = null;");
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

      sb.AppendLine($"    {fieldName} = {initExpr};");
    }

    sb.AppendLine();

    sb.AppendLine("    // User services: built on first read; a new app drops the previous app's instances");
    foreach (ServiceDefinition service in sortedServices)
      sb.AppendLine($"    {GetServiceFieldName(service.ImplementationTypeName)} = null;");

    BehaviorEmitter.EmitLoggingBehaviorResets(sb, behaviors, behaviorServices, loggerFactoryFieldName);

    sb.AppendLine("  }");
    sb.AppendLine();
  }
}
