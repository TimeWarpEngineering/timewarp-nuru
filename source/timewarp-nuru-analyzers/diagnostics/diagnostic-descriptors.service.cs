#region Purpose
// Descriptors for NURU05x service diagnostics, reported when source-generated DI cannot handle a
// registration.
#endregion

#region Design
// - All service validation is skipped when UseMicrosoftDependencyInjection is enabled.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  internal const string ServiceCategory = "Service.Validation";

  public static readonly DiagnosticDescriptor UnregisteredServiceDiagnosticDescriptor = new(
    id: "NURU050",
    title: "Handler requires unregistered service",
    messageFormat: "Handler requires service '{0}' but it is not registered in ConfigureServices. Register it or use .UseMicrosoftDependencyInjection() for runtime DI.",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Source-generated DI requires all services to be explicitly registered. Either add the registration or opt into runtime DI with .UseMicrosoftDependencyInjection().");

  public static readonly DiagnosticDescriptor ServiceHasConstructorDependenciesDiagnosticDescriptor = new(
    id: "NURU051",
    title: "Service has constructor dependencies",
    messageFormat: "Service '{0}' has constructor dependencies ({1}). Register these dependencies or use .UseMicrosoftDependencyInjection() for automatic resolution.",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Source-generated DI uses static instantiation (new T()). Services with constructor parameters require either explicit dependency registration or runtime DI with .UseMicrosoftDependencyInjection().");

  public static readonly DiagnosticDescriptor ExtensionMethodRegistrationDiagnosticDescriptor = new(
    id: "NURU052",
    title: "Extension method registration not analyzable",
    messageFormat: "Nuru did not instantiate anything '{0}()' registered. Call .UseMicrosoftDependencyInjection() or register the injected types with AddSingleton<,> yourself.",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "Nuru lowers pure IServiceCollection AddX scripts of public closed types. Cannot-decompile, impurity, builders, factories, and unlowerable APIs leave the invocation opaque. Call .UseMicrosoftDependencyInjection() or register the injected types with AddSingleton<,> yourself.");

  public static readonly DiagnosticDescriptor FactoryDelegateNotSupportedDiagnosticDescriptor = new(
    id: "NURU053",
    title: "Factory delegate registration not supported",
    messageFormat: "Service '{0}' uses factory delegate registration. Use .UseMicrosoftDependencyInjection() for factory support or register with type mapping.",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Source-generated DI cannot execute factory delegates at compile time. Use .UseMicrosoftDependencyInjection() for runtime DI with factory-based registrations.");

  public static readonly DiagnosticDescriptor InternalTypeNotAccessibleDiagnosticDescriptor = new(
    id: "NURU054",
    title: "Internal type not accessible",
    messageFormat: "Cannot instantiate internal type '{0}' from generated code. Make it public, add [InternalsVisibleTo], or use .UseMicrosoftDependencyInjection().",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Generated code compiles into the app assembly, so it can reach the app's own internal types but not a private nested type or an internal type from another assembly without [InternalsVisibleTo]. Either expose the type or use .UseMicrosoftDependencyInjection() for runtime DI.");

  public static readonly DiagnosticDescriptor CircularDependencyDiagnosticDescriptor = new(
    id: "NURU055",
    title: "Circular dependency detected",
    messageFormat: "Circular dependency detected: {0}. Services cannot depend on each other. Refactor to break the cycle or use .UseMicrosoftDependencyInjection().",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Source-generated DI cannot resolve circular dependencies at compile time. Refactor the services to eliminate the cycle, or use .UseMicrosoftDependencyInjection() for runtime DI which handles cycles via lazy resolution.");

  public static readonly DiagnosticDescriptor LifetimeMismatchDiagnosticDescriptor = new(
    id: "NURU056",
    title: "Service lifetime mismatch",
    messageFormat: "Service '{0}' ({1} lifetime) depends on '{2}' ({3} lifetime), which does not live as long. If intentional, use #pragma warning disable NURU056.",
    category: ServiceCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "A longer-lived service depending on a shorter-lived service receives an instance that can be disposed while the consumer still holds it. If this is desired behavior, suppress the warning with #pragma warning disable NURU056.");
}
