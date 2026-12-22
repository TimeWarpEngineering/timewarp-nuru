#region Purpose
// Generator model for a route handler, holding everything needed to emit its invocation code.
#endregion

#region Design
// - `FullTypeName` is set for command and method handlers; `MethodName` only for method handlers;
//   `LambdaBodySource` only for delegate handlers.
// - `HasAsyncModifier` (delegate handlers) means the lambda is declared `async`, so an expression body
//   already holds its own awaits and must be emitted verbatim.
// - Command handlers are always async and always take a CancellationToken (`Handler.Handle` is async).
// - `NestedHandlerFactoryConstructible` is true only when the nested Handler is declared in this compilation
//   and has exactly one public constructor whose parameters are all required services; generated code then
//   registers it with an explicit `new` factory so CA1812 sees the instantiation.
// - `ForMediator` dispatches through `IMediator.Send`; `HandlerVisible` is false when no handler type is
//   visible at build time.
// - `ProblemRendererTypeName` is the one visible `IResponseRenderer<SharedProblemDetails>` for a problem
//   pair, used when no renderer is registered.
// - `SuccessResultValueKind` records whether a problem pair's success type can be null or is an enum;
//   `RenderedResultValueKind` picks that for a problem pair and the (awaited) return type's kind otherwise.
// - `HandlerReturnType.ResultValueKind` comes from the semantic model (can be null, or is an enum);
//   `UnwrappedTypeName` is the T of `Task<T>`, null for void and plain Task, so `HasValue` is false for
//   those.
// - `RouteParameters` excludes service-sourced parameters; `ServiceParameters` are resolved from the service
//   provider.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record HandlerDefinition(
  HandlerKind HandlerKind,
  string? FullTypeName,
  string? MethodName,
  string? LambdaBodySource,
  bool IsExpressionBody,
  EquatableArray<ParameterBinding> ParametersEquatableArray,
  HandlerReturnType HandlerReturnType,
  bool IsAsync,
  bool RequiresCancellationToken,
  bool RequiresServiceProvider,
  string? NestedHandlerTypeName = null,
  EquatableArray<ParameterBinding> ConstructorDependenciesEquatableArray = default,
  bool HasAsyncModifier = false,
  bool HandlerVisible = true,
  string? HandlerInterfaceName = null,
  bool ReturnsProblemPair = false,
  string? SuccessTypeName = null,
  string? RendererTypeName = null,
  EquatableArray<string> ConstructorArgumentsEquatableArray = default,
  string? ProblemRendererTypeName = null,
  bool NestedHandlerFactoryConstructible = false,
  ResultValueKind SuccessResultValueKind = ResultValueKind.MaybeNull)
{
  public static HandlerDefinition ForDelegate(
    EquatableArray<ParameterBinding> parametersEquatableArray,
    HandlerReturnType handlerReturnType,
    bool isAsync,
    string? lambdaBodySource = null,
    bool isExpressionBody = true,
    bool requiresCancellationToken = false)
  {
    return new HandlerDefinition(
      HandlerKind: HandlerKind.Delegate,
      FullTypeName: null,
      MethodName: null,
      LambdaBodySource: lambdaBodySource,
      IsExpressionBody: isExpressionBody,
      ParametersEquatableArray: parametersEquatableArray,
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: requiresCancellationToken,
      RequiresServiceProvider: false);
  }

  public static HandlerDefinition ForCommand(
    string commandTypeName,
    string nestedHandlerTypeName,
    EquatableArray<ParameterBinding> propertyBindingsEquatableArray,
    EquatableArray<ParameterBinding> constructorDependenciesEquatableArray,
    HandlerReturnType handlerReturnType)
  {
    return new HandlerDefinition(
      HandlerKind: HandlerKind.Command,
      FullTypeName: commandTypeName,
      MethodName: null,
      LambdaBodySource: null,
      IsExpressionBody: false,
      ParametersEquatableArray: propertyBindingsEquatableArray,
      HandlerReturnType: handlerReturnType,
      IsAsync: true,
      RequiresCancellationToken: true,
      RequiresServiceProvider: constructorDependenciesEquatableArray.Length > 0,
      NestedHandlerTypeName: nestedHandlerTypeName,
      ConstructorDependenciesEquatableArray: constructorDependenciesEquatableArray);
  }

  public static HandlerDefinition ForMediator(
    string commandTypeName,
    EquatableArray<ParameterBinding> propertyBindingsEquatableArray,
    HandlerReturnType handlerReturnType,
    bool handlerVisible,
    string? handlerInterfaceName,
    bool returnsProblemPair,
    string? successTypeName,
    string? rendererTypeName,
    EquatableArray<string> constructorArgumentsEquatableArray = default,
    string? problemRendererTypeName = null,
    ResultValueKind successResultValueKind = ResultValueKind.MaybeNull)
  {
    return new HandlerDefinition(
      HandlerKind: HandlerKind.Command,
      FullTypeName: commandTypeName,
      MethodName: null,
      LambdaBodySource: null,
      IsExpressionBody: false,
      ParametersEquatableArray: propertyBindingsEquatableArray,
      HandlerReturnType: handlerReturnType,
      IsAsync: true,
      RequiresCancellationToken: true,
      RequiresServiceProvider: false,
      NestedHandlerTypeName: null,
      HandlerVisible: handlerVisible,
      HandlerInterfaceName: handlerInterfaceName,
      ReturnsProblemPair: returnsProblemPair,
      SuccessTypeName: successTypeName,
      RendererTypeName: rendererTypeName,
      ConstructorArgumentsEquatableArray: constructorArgumentsEquatableArray,
      ProblemRendererTypeName: problemRendererTypeName,
      SuccessResultValueKind: successResultValueKind);
  }

  public static HandlerDefinition ForMethod(
    string fullTypeName,
    string methodName,
    EquatableArray<ParameterBinding> parametersEquatableArray,
    HandlerReturnType handlerReturnType,
    bool isAsync,
    bool requiresCancellationToken = false,
    bool requiresServiceProvider = false)
  {
    return new HandlerDefinition(
      HandlerKind: HandlerKind.Method,
      FullTypeName: fullTypeName,
      MethodName: methodName,
      LambdaBodySource: null,
      IsExpressionBody: false,
      ParametersEquatableArray: parametersEquatableArray,
      HandlerReturnType: handlerReturnType,
      IsAsync: isAsync,
      RequiresCancellationToken: requiresCancellationToken,
      RequiresServiceProvider: requiresServiceProvider);
  }

  public ResultValueKind RenderedResultValueKind =>
    ReturnsProblemPair && SuccessTypeName is not null ? SuccessResultValueKind : HandlerReturnType.ResultValueKind;

  public bool HasParameters => ParametersEquatableArray.Length > 0;

  public IEnumerable<ParameterBinding> RouteParameters =>
    ParametersEquatableArray.Where(parameterBinding => parameterBinding.BindingSource != BindingSource.Service);

  public IEnumerable<ParameterBinding> ServiceParameters =>
    ParametersEquatableArray.Where(parameterBinding => parameterBinding.BindingSource == BindingSource.Service);
}

public enum HandlerKind
{
  Delegate,

  Command,

  Method
}

public sealed record HandlerReturnType(
  string FullTypeName,
  string ShortTypeName,
  bool IsVoid,
  bool IsTask,
  string? UnwrappedTypeName,
  ResultValueKind ResultValueKind = ResultValueKind.MaybeNull)
{
  public static readonly HandlerReturnType VoidHandlerReturnType = new(
    FullTypeName: "void",
    ShortTypeName: "void",
    IsVoid: true,
    IsTask: false,
    UnwrappedTypeName: null);

  public static readonly HandlerReturnType TaskHandlerReturnType = new(
    FullTypeName: "global::System.Threading.Tasks.Task",
    ShortTypeName: "Task",
    IsVoid: false,
    IsTask: true,
    UnwrappedTypeName: null);

  public static HandlerReturnType TaskOf(
    string innerTypeName,
    string shortInnerTypeName,
    ResultValueKind resultValueKind = ResultValueKind.MaybeNull) => new(
    FullTypeName: $"global::System.Threading.Tasks.Task<{innerTypeName}>",
    ShortTypeName: $"Task<{shortInnerTypeName}>",
    IsVoid: false,
    IsTask: true,
    UnwrappedTypeName: innerTypeName,
    ResultValueKind: resultValueKind);

  public static HandlerReturnType Of(
    string fullTypeName,
    string shortTypeName,
    ResultValueKind resultValueKind = ResultValueKind.MaybeNull) => new(
    FullTypeName: fullTypeName,
    ShortTypeName: shortTypeName,
    IsVoid: false,
    IsTask: false,
    UnwrappedTypeName: null,
    ResultValueKind: resultValueKind);

  public bool HasValue => !IsVoid && (!IsTask || UnwrappedTypeName is not null);
}
