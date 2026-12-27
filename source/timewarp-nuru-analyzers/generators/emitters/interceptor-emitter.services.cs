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
// - REPL commands and isolated calls keep Scoped instances on __NuruCall so concurrent calls
//   never share or dispose each other's scope. CLI runs use app fields.
// - Framework service fields are collected
//   from all services including Transient, because Transient services are instantiated inline but still need
//   them.
// - Service fields are built on first read by their `__Resolve` accessor, so a call that never reaches a
//   service (a built-in, a parse error, a forwarded route) never constructs it.
// - The caller disposes NuruApp after its last call. Its generated state releases owned instances in
//   reverse creation order. Runtime DI disposes its own singletons when the state disposes the root.
//   Source-generated singletons, CLI scoped instances, behaviors and AddLogging factories are tracked
//   directly. The terminal and telemetry logger factory are borrowed. Command leases own call scopes.
// - The source-gen mediator bridge returns borrowed services through transient factories. Disposing that
//   bridge would dispose the same singleton or command instance again for every resolution.
// - AsyncLocal selects a call and its app, including nested dispatch. The app lock serializes first use.
// - EnsureServicesInitialized receives the running app's own logger factory (see GetLoggerFactorySource) and
//   a null `configuration` when the app reads none (see ResolveBlankConfiguration). A service's ILogger<T> or
//   ILoggerFactory comes from the AddLogging or telemetry factory, like a handler's or behavior's, and reads
//   the running app's factory so a second app never logs through the first app's.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private static void EmitServiceFields(StringBuilder stringBuilder, IEnumerable<ServiceDefinition> services, bool requiresMediator, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations, EquatableArray<AppModel> appsEquatableArray, ImmutableArray<HandlerDefinition> handlerFactories, ImmutableArray<ParameterBinding> endpointOptionsBindings)
  {
    ImmutableArray<ServiceDefinition> allServices = [.. services];

    HashSet<string> frameworkServiceTypes = [with(StringComparer.Ordinal)];
    Dictionary<string, ParameterBinding> options = [with(StringComparer.Ordinal)];
    foreach (ParameterBinding parameterBinding in CollectFrameworkBindings(allServices, appsEquatableArray))
    {
      if (ServiceResolverEmitter.TryGetOptionsInnerType(parameterBinding.ParameterTypeName, out _))
      {
        options[parameterBinding.ParameterTypeName] = parameterBinding;
        frameworkServiceTypes.Add("global::Microsoft.Extensions.Configuration.IConfigurationRoot");
      }
      else
      {
        frameworkServiceTypes.Add(parameterBinding.ParameterTypeName);
      }
    }

    ImmutableArray<ServiceDefinition> processServices =
    [
      .. allServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime is ServiceLifetime.Singleton or ServiceLifetime.Scoped)
        .DistinctBy(static eachServiceDefinition => eachServiceDefinition.ImplementationTypeName)
    ];

    stringBuilder.AppendLine("""
      private sealed partial class __AppState : global::System.IAsyncDisposable
      {
        public readonly global::System.Threading.Lock InitLock = new();
        private readonly global::System.Collections.Generic.List<object> Owned = new();

        public T Own<T>(T instance)
        {
          if (instance is global::System.IDisposable or global::System.IAsyncDisposable)
          {
            lock (InitLock)
              Owned.Add(instance);
          }
          return instance;
        }

        public global::System.Threading.Tasks.ValueTask DisposeAsync() => DisposeServicesAsync(Owned.ToArray());
      }

      private static __AppState __State => __CurrentCall.State;
      private static global::System.Threading.Lock __nuruInitLock => __State.InitLock;
    """);
    EmitAppField(stringBuilder, "global::TimeWarp.Terminal.ITerminal", "__fw_ITerminal");
    EmitAppField(stringBuilder, "global::TimeWarp.Nuru.NuruApp", "__fw_NuruApp");

    HashSet<string> frameworkFieldNames = [with(StringComparer.Ordinal), "__fw_ITerminal", "__fw_NuruApp"];
    foreach (string frameworkType in frameworkServiceTypes)
    {
      string fieldName = FrameworkServices.GetFieldName(frameworkType);
      if (!frameworkFieldNames.Add(fieldName))
        continue;

      EmitAppField(stringBuilder, frameworkType, fieldName);
    }

    foreach (ParameterBinding parameterBinding in options.Values)
      EmitOptionsResolver(stringBuilder, parameterBinding);

    if (loggerFactoryFieldName is not null)
      EmitAppField(stringBuilder, "global::Microsoft.Extensions.Logging.ILoggerFactory", loggerFactoryFieldName);

    foreach (ServiceDefinition serviceDefinition in processServices)
    {
      string fieldName = GetServiceFieldName(serviceDefinition.ImplementationTypeName);
      EmitAppField(stringBuilder, serviceDefinition.ImplementationTypeName, fieldName);
    }

    List<(string TypeName, string Name)> callFields =
    [
      .. processServices
        .Where(static eachServiceDefinition => eachServiceDefinition.ServiceLifetime == ServiceLifetime.Scoped)
        .Select(static eachServiceDefinition => (eachServiceDefinition.ImplementationTypeName, ServiceScopeExpressions.CommandField(eachServiceDefinition.ImplementationTypeName)))
    ];

    stringBuilder.AppendLine("  private sealed partial class __NuruCall(__AppState state)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    public readonly __AppState State = state;");
    stringBuilder.AppendLine("    public bool ReplCommandActive;");
    stringBuilder.AppendLine("    public readonly global::System.Collections.Generic.List<object> CommandDisposables = new();");
    foreach ((string typeName, string name) in callFields)
      stringBuilder.AppendLine($"    public {typeName}? {name};");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("  private static readonly global::System.Threading.AsyncLocal<__NuruCall?> __nuruCall = new();");
    stringBuilder.AppendLine("  private static __NuruCall __CurrentCall => __nuruCall.Value!;");
    foreach ((string typeName, string name) in callFields)
      stringBuilder.AppendLine($"  private static {typeName}? {name} {{ get => __CurrentCall.{name}; set => __CurrentCall.{name} = value; }}");

    stringBuilder.AppendLine("  private static bool __replCommandActive { get => __CurrentCall.ReplCommandActive; set => __CurrentCall.ReplCommandActive = value; }");
    stringBuilder.AppendLine("  private static global::System.Collections.Generic.List<object> __commandDisposables => __CurrentCall.CommandDisposables;");

    stringBuilder.AppendLine();

    EmitEnsureServicesInitialized(stringBuilder, frameworkServiceTypes, requiresMediator, loggerFactoryFieldName, appsEquatableArray);
    EmitSourceGenScopeMethods(stringBuilder, allServices, processServices, new ServiceResolver(allServices, httpClientConfigurations));

    if (requiresMediator)
      EmitSourceGenMediator(stringBuilder, allServices, generatedMediatorNamespace, loggerFactoryFieldName, httpClientConfigurations, handlerFactories, endpointOptionsBindings);
  }

  private static void EmitAppField(StringBuilder stringBuilder, string typeName, string fieldName)
  {
    stringBuilder.AppendLine($"  private sealed partial class __AppState {{ public {typeName}? {fieldName}; }}");
    stringBuilder.AppendLine($"  private static {typeName}? {fieldName} {{ get => __State.{fieldName}; set => __State.{fieldName} = value; }}");
  }

  private static void EmitSourceGenMediator(StringBuilder stringBuilder, ImmutableArray<ServiceDefinition> allServices, string? generatedMediatorNamespace, string? loggerFactoryFieldName, ImmutableArray<HttpClientConfiguration> httpClientConfigurations = default, ImmutableArray<HandlerDefinition> handlerFactories = default, ImmutableArray<ParameterBinding> endpointOptionsBindings = default)
  {
    const string Sce = "global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions";

    stringBuilder.AppendLine("  // Source-gen DI: ISender / IPublisher / IMediator from the TimeWarp.Mediator generated mediator");
    EmitAppField(stringBuilder, "global::Microsoft.Extensions.Configuration.IConfigurationRoot", "__mediatorConfiguration");
    EmitAppField(stringBuilder, "global::System.IServiceProvider", "__mediatorServiceProvider");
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
        ? ServiceScopeExpressions.Construct(serviceDefinition, new ServiceResolver(allServices, httpClientConfigurations), ServiceResolveMode.Command)
        : ServiceScopeExpressions.Read(serviceDefinition, ServiceResolveMode.Command);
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

  private static IEnumerable<ParameterBinding> CollectFrameworkBindings(
    ImmutableArray<ServiceDefinition> services, EquatableArray<AppModel> appsEquatableArray)
  {
    foreach (ServiceDefinition serviceDefinition in services)
    {
      foreach (ConstructorParameter constructorParameter in serviceDefinition.ConstructorParametersEquatableArray)
      {
        if (FrameworkServices.IsFrameworkServiceType(constructorParameter.TypeName))
          yield return constructorParameter.ParameterBinding;
      }
    }

    foreach (AppModel appModel in appsEquatableArray)
    {
      foreach (ParameterBinding parameterBinding in appModel.BehaviorsEquatableArray.SelectMany(static eachBehaviorDefinition => eachBehaviorDefinition.ConstructorDependenciesEquatableArray))
      {
        string typeName = parameterBinding.ParameterTypeName;
        if (ServiceResolverEmitter.IsConfigurationType(typeName)
            || (!appModel.UseMicrosoftDependencyInjection && FrameworkServices.IsFrameworkServiceType(typeName)))
        {
          yield return parameterBinding;
        }
      }
    }
  }

  private static void EmitOptionsResolver(StringBuilder stringBuilder, ParameterBinding parameterBinding)
  {
    if (!ServiceResolverEmitter.TryDescribeBoundOptions(parameterBinding, out string innerTypeName, out string sectionKey))
      return;

    string typeName = parameterBinding.ParameterTypeName;
    string fieldName = FrameworkServices.GetFieldName(typeName);
    EmitAppField(stringBuilder, typeName, fieldName);
    stringBuilder.AppendLine($"  private static {typeName} {ServiceScopeExpressions.ResolverName(fieldName)}()");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    lock (__nuruInitLock)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      if ({fieldName} is {{ }} cached) return cached;");
    ServiceResolverEmitter.EmitOptionsBinding(stringBuilder, typeName, innerTypeName, "__resolved",
      sectionKey, parameterBinding.ValidatorTypeName, "      ", "__fw_IConfigurationRoot!");
    stringBuilder.AppendLine($"      return {fieldName} = __resolved;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static bool NeedsBehaviorAppIndex(EquatableArray<AppModel> appsEquatableArray) =>
    appsEquatableArray.Length > 1 && appsEquatableArray.Any(static appModel => appModel.BehaviorsEquatableArray.Length > 0);

  private static void EmitEnsureServicesInitialized(StringBuilder stringBuilder, HashSet<string> frameworkServiceTypes, bool requiresMediator, string? loggerFactoryFieldName, EquatableArray<AppModel> appsEquatableArray)
  {
    bool selectApp = NeedsBehaviorAppIndex(appsEquatableArray);
    string appParameter = selectApp ? ", int appIndex" : "";
    string appArgument = selectApp ? ", appIndex" : "";
    string loggerFactoryParameter = loggerFactoryFieldName is null
      ? ""
      : ", global::Microsoft.Extensions.Logging.ILoggerFactory? loggerFactory";
    string loggerFactoryArgument = loggerFactoryFieldName is null ? "" : ", loggerFactory";

    stringBuilder.AppendLine($"  private static void EnsureServicesInitialized(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter}{appParameter})");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    lock (__nuruInitLock)");
    stringBuilder.AppendLine($"      EnsureServicesInitializedLocked(app, configuration{loggerFactoryArgument}{appArgument});");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"  private static void EnsureServicesInitializedLocked(NuruApp app, global::Microsoft.Extensions.Configuration.IConfigurationRoot? configuration{loggerFactoryParameter}{appParameter})");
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

    for (int index = 0; index < appsEquatableArray.Length; index++)
    {
      AppModel appModel = appsEquatableArray[index];
      if (appModel.BehaviorsEquatableArray.Length == 0)
        continue;

      if (selectApp)
      {
        stringBuilder.AppendLine($"    if (appIndex == {index})");
        stringBuilder.AppendLine("    {");
      }

      BehaviorEmitter.EmitBehaviorInitializers(stringBuilder, appModel, selectApp ? $"_{index}" : "", loggerFactoryFieldName);
      if (selectApp)
        stringBuilder.AppendLine("    }");
    }

    stringBuilder.AppendLine("    __fw_NuruApp = app;");

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }
}
