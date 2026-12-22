#region Purpose
// Generator model for the middleware pipeline that wraps a route's handler.
#endregion

#region Design
// - `HasAuthorization`, `HasValidation` and `HasLogging` are derived from the middleware kinds by `Create`.
// - `ExecutionPhase.Wrap` runs both before and after the handler; `BeforeHandler`, `AfterHandler` and
//   `Wrapping` filter by phase.
// - `MiddlewareDefinition.Order` is the explicit order within the pipeline; `Configuration` is optional
//   key/value settings.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record PipelineDefinition(
  EquatableArray<MiddlewareDefinition> MiddlewareEquatableArray,
  bool HasAuthorization,
  bool HasValidation,
  bool HasLogging)
{
  public static readonly PipelineDefinition EmptyPipelineDefinition = new(
    MiddlewareEquatableArray: [],
    HasAuthorization: false,
    HasValidation: false,
    HasLogging: false);

  public static PipelineDefinition Create(EquatableArray<MiddlewareDefinition> middlewareEquatableArray)
  {
    bool hasAuth = middlewareEquatableArray.Any(middlewareDefinition => middlewareDefinition.MiddlewareKind == MiddlewareKind.Authorization);
    bool hasValidation = middlewareEquatableArray.Any(middlewareDefinition => middlewareDefinition.MiddlewareKind == MiddlewareKind.Validation);
    bool hasLogging = middlewareEquatableArray.Any(middlewareDefinition => middlewareDefinition.MiddlewareKind == MiddlewareKind.Logging);

    return new PipelineDefinition(
      MiddlewareEquatableArray: middlewareEquatableArray,
      HasAuthorization: hasAuth,
      HasValidation: hasValidation,
      HasLogging: hasLogging);
  }

  public static PipelineDefinition With(MiddlewareDefinition middlewareDefinition)
    => Create([middlewareDefinition]);

  public bool HasMiddleware => MiddlewareEquatableArray.Length > 0;

  public IEnumerable<MiddlewareDefinition> BeforeHandler =>
    MiddlewareEquatableArray.Where(middlewareDefinition => middlewareDefinition.ExecutionPhase == ExecutionPhase.Before);

  public IEnumerable<MiddlewareDefinition> AfterHandler =>
    MiddlewareEquatableArray.Where(middlewareDefinition => middlewareDefinition.ExecutionPhase == ExecutionPhase.After);

  public IEnumerable<MiddlewareDefinition> Wrapping =>
    MiddlewareEquatableArray.Where(middlewareDefinition => middlewareDefinition.ExecutionPhase == ExecutionPhase.Wrap);
}

public sealed record MiddlewareDefinition(
  string FullTypeName,
  MiddlewareKind MiddlewareKind,
  ExecutionPhase ExecutionPhase,
  int Order,
  ImmutableDictionary<string, string>? Configuration)
{
  public static MiddlewareDefinition Create(
    string fullTypeName,
    MiddlewareKind middlewareKind = MiddlewareKind.Custom,
    ExecutionPhase executionPhase = ExecutionPhase.Wrap,
    int order = 0,
    ImmutableDictionary<string, string>? configuration = null)
  {
    return new MiddlewareDefinition(
      FullTypeName: fullTypeName,
      MiddlewareKind: middlewareKind,
      ExecutionPhase: executionPhase,
      Order: order,
      Configuration: configuration);
  }

  public string ShortTypeName
  {
    get
    {
      string typeName = FullTypeName;
      if (typeName.StartsWith("global::", StringComparison.Ordinal))
        typeName = typeName[8..];

      int lastDot = typeName.LastIndexOf('.', StringComparison.Ordinal);
      return lastDot >= 0 ? typeName[(lastDot + 1)..] : typeName;
    }
  }

  public bool HasConfiguration => Configuration?.Count > 0;
}

public enum MiddlewareKind
{
  Custom,

  Authorization,

  Validation,

  Logging,

  ErrorHandling,

  Caching,

  RateLimiting,

  Telemetry
}

public enum ExecutionPhase
{
  Before,

  After,

  Wrap
}
