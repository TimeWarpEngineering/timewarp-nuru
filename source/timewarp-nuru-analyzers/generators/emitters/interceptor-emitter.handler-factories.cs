#region Purpose
// InterceptorEmitter partial: explicit constructor factories for nested [NuruRoute] handlers
// in the containers that hold the TimeWarp.Mediator generated mediator.
#endregion
#region Design
// The TimeWarp.Mediator generator registers each handler as AddScoped<Handler>(services), so the
// container builds it by reflection and the compiler never sees `new Handler(...)`. An internal
// handler then trips CA1812 in any consumer that compiles it with the rule on: TimeWarp.Nuru.DevCli
// ships its endpoints as source, and every repo taking the generated dev CLI hits it.
//
// After AddGeneratedMediator(services) the generator swaps each such descriptor for one with the
// same service type and lifetime whose factory calls the handler's constructor, resolving every
// argument with GetRequiredService. That is how the container activates a single-constructor type
// with required parameters, so behavior does not change, and CA1812 counts the instantiation.
// IOptions<T> is not a user service. The source-gen container registers it first, bound from
// IConfiguration, so this GetRequiredService call resolves. A runtime-DI container does not get
// that registration: services.Configure<T> in the user's ConfigureServices supplies it.
// __UseHandlerFactory replaces only a descriptor the mediator added (non-keyed, implementation type
// is the handler); with none it adds nothing. Registrations made after it (a runtime-DI app's own
// ConfigureServices) still win. Handlers the container could build differently (several public
// constructors, optional or params arguments) keep the reflection registration; see
// EndpointExtractor.IsFactoryConstructible.
// - EmitHandlerFactoryRegistrations must run right after the line that registers the generated mediator into
//   `services`, so later registrations (a runtime-DI app's own ConfigureServices) still win.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static partial class InterceptorEmitter
{
  private const string HandlerFactoryHelper = "__UseHandlerFactory";

  private static ImmutableArray<HandlerDefinition> CollectHandlerFactories(GeneratorModel generatorModel) =>
  [
    .. generatorModel.AllRoutes
      .Select(static routeDefinition => routeDefinition.HandlerDefinition)
      .Where(static handlerDefinition => handlerDefinition.HandlerKind == HandlerKind.Command
        && handlerDefinition.NestedHandlerTypeName is not null
        && handlerDefinition.NestedHandlerFactoryConstructible)
      .DistinctBy(static handlerDefinition => handlerDefinition.NestedHandlerTypeName, StringComparer.Ordinal)
      .OrderBy(static handlerDefinition => handlerDefinition.NestedHandlerTypeName, StringComparer.Ordinal)
  ];

  private static void EmitHandlerFactoryHelper(StringBuilder stringBuilder)
  {
    const string Di = "global::Microsoft.Extensions.DependencyInjection";

    stringBuilder.AppendLine("  // Swaps the generated mediator's reflection-activated handler registration for an explicit");
    stringBuilder.AppendLine("  // constructor call with the same lifetime, so code analysis (CA1812) sees the handler built.");
    stringBuilder.AppendLine($"  private static void {HandlerFactoryHelper}<THandler>({Di}.IServiceCollection services, global::System.Func<global::System.IServiceProvider, THandler> factory)");
    stringBuilder.AppendLine("    where THandler : class");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine("    for (int i = services.Count - 1; i >= 0; i--)");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine($"      {Di}.ServiceDescriptor descriptor = services[i];");
    stringBuilder.AppendLine("      if (descriptor.ServiceType != typeof(THandler) || descriptor.IsKeyedService || descriptor.ImplementationType != typeof(THandler))");
    stringBuilder.AppendLine("        continue;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine($"      services[i] = new {Di}.ServiceDescriptor(typeof(THandler), factory, descriptor.Lifetime);");
    stringBuilder.AppendLine("      return;");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  private static void EmitHandlerFactoryRegistrations(StringBuilder stringBuilder, ImmutableArray<HandlerDefinition> handlers, string indent)
  {
    const string Resolve = "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService";

    foreach (HandlerDefinition handlerDefinition in handlers)
    {
      ImmutableArray<ParameterBinding> dependencies = handlerDefinition.ConstructorDependenciesEquatableArray;
      string lambdaParameter = dependencies.Length == 0 ? "_" : "sp";
      string arguments = string.Join(", ", dependencies.Select(static parameterBinding => $"{Resolve}<{parameterBinding.ParameterTypeName}>(sp)"));

      stringBuilder.AppendLine($"{indent}{HandlerFactoryHelper}<{handlerDefinition.NestedHandlerTypeName}>(services, static {lambdaParameter} => new {handlerDefinition.NestedHandlerTypeName}({arguments}));");
    }
  }
}
