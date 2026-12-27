#region Purpose
// Descriptors for NURU_H handler diagnostics, reported when a handler shape cannot be compiled into
// generated code.
#endregion

#region Design
// - Handler descriptors are reported by NuruHandlerAnalyzer when an unsupported handler shape is detected.
// - Instance-method handlers (H001) are rejected because they capture `this`, which cannot be resolved at
//   compile time.
// - Closures (H002) are rejected because captured variables cannot be resolved in generated code.
// - Handlers may only be lambdas, static methods or local functions (H003); private methods (H004) are not
//   callable from generated code.
// - Handler parameter names must match the route segments (H005) or the generated code does not compile.
// - Discard parameters (H006) are rejected because the lambda body is inlined and a discard cannot be
//   referenced.
// - ILogger injection without logging configuration (H007) is fixed by adding `.ConfigureServices(s =>
//   s.AddLogging(...))`.
#endregion

namespace TimeWarp.Nuru;

internal static partial class DiagnosticDescriptors
{
  internal const string HandlerCategory = "Handler.Validation";

  public static readonly DiagnosticDescriptor InstanceMethodNotSupportedDiagnosticDescriptor = new(
    id: "NURU_H001",
    title: "Instance method handler not supported",
    messageFormat: "Instance method '{0}' cannot be used as handler. Use a lambda, static method, or local function instead.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Instance methods capture 'this' which cannot be resolved at compile-time. Use a lambda expression, static method, or local function instead.");

  public static readonly DiagnosticDescriptor ClosureNotAllowedDiagnosticDescriptor = new(
    id: "NURU_H002",
    title: "Closure detected in handler",
    messageFormat: "Handler lambda captures external variable(s): {0}. Lambdas with closures are not supported. Use a static method, return values, or refactor to avoid capturing variables.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Lambda handlers cannot capture variables from the enclosing scope because the lambda body is inlined into generated code where captured variables do not exist. Use handler return values, static methods, or command classes instead.");

  public static readonly DiagnosticDescriptor UnsupportedHandlerExpressionDiagnosticDescriptor = new(
    id: "NURU_H003",
    title: "Unsupported handler expression",
    messageFormat: "Handler expression of type '{0}' is not supported. Use a lambda, static method, or local function.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Only lambda expressions, static methods, and local functions are supported as handlers.");

  public static readonly DiagnosticDescriptor PrivateMethodNotAccessibleDiagnosticDescriptor = new(
    id: "NURU_H004",
    title: "Private method handler not accessible",
    messageFormat: "Private method '{0}' cannot be used as handler. Handler generation will be skipped. Make the method internal or public, or use a lambda expression.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "Private methods cannot be called from generated handlers. The route will use the delegate invoker instead. To generate a handler, make the method internal or public.");

  public static readonly DiagnosticDescriptor ParameterNameMismatchDiagnosticDescriptor = new(
    id: "NURU_H005",
    title: "Handler parameter name doesn't match route segment",
    messageFormat: "Handler parameter '{0}' doesn't match any route segment; available segments: {1}",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Handler parameter names must match route segment names for the generated code to compile correctly. The lambda body is inlined in generated code and uses these variable names directly.");

  public static readonly DiagnosticDescriptor DiscardParameterNotSupportedDiagnosticDescriptor = new(
    id: "NURU_H006",
    title: "Discard parameter not supported in handler",
    messageFormat: "Handler lambda uses discard parameter '_'. Discards are not supported because the lambda body is inlined into generated code. Use named parameters instead.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Lambda handlers cannot use discard parameters ('_') because the lambda body is inlined into generated code where discards cannot be referenced. Use named parameters that match the route segments.");

  public static readonly DiagnosticDescriptor LoggerInjectedWithoutConfigurationDiagnosticDescriptor = new(
    id: "NURU_H007",
    title: "ILogger<T> injected without logging configuration",
    messageFormat: "ILogger<{0}> is injected but no logging is configured. Add .ConfigureServices(s => s.AddLogging(...)) to enable logging output, or logging will use NullLogger.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "When ILogger<T> is injected into a behavior or handler but no logging is configured via AddLogging(), a NullLogger is used which discards all log output. Add ConfigureServices with AddLogging to enable actual logging.");

  public static readonly DiagnosticDescriptor MissingHandlerDiagnosticDescriptor = new(
    id: "NURU_H008",
    title: "No handler visible for operation",
    messageFormat: "No IRequestHandler for '{0}' is visible to this compilation. Add one, or invoking this route exits 1.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true,
    description: "An [Operation] endpoint needs a TimeWarp.Mediator IRequestHandler that this compilation can see: in this project, or public in a referenced assembly. The generator warns when none is visible, and the project still builds. Invoking that route returns exit code 1. TimeWarp.Mediator 15 dispatches only handlers in its compile-time graph, so a handler registered at run time is not used.");

  public static readonly DiagnosticDescriptor UnconstructableEndpointDiagnosticDescriptor = new(
    id: "NURU_H009",
    title: "Endpoint type has no callable constructor",
    messageFormat: "Nuru cannot construct '{0}': {1}",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Error,
    isEnabledByDefault: true,
    description: "Nuru builds the endpoint with new() when an accessible constructor takes no arguments (every parameter optional counts). Otherwise it calls an accessible constructor whose parameters all match, ignoring case, public settable properties that are bound as route parameters or options. An abstract or static type cannot be an endpoint. A type that fails these rules is skipped.");

  public static readonly DiagnosticDescriptor MissingJsonRegistrationDiagnosticDescriptor = new(
    id: "NURU_H010",
    title: "Route result has no JSON registration",
    messageFormat: "Route '{0}' returns '{1}' without a JsonSerializable registration in NuruUserTypesJsonContext. Check that TimeWarp.Nuru.Build runs before compilation.",
    category: HandlerCategory,
    defaultSeverity: DiagnosticSeverity.Warning,
    isEnabledByDefault: true);
}
