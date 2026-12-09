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
  EquatableArray<MiddlewareDefinition> Middleware,
  bool HasAuthorization,
  bool HasValidation,
  bool HasLogging)
{
  public static readonly PipelineDefinition Empty = new(
    Middleware: [],
    HasAuthorization: false,
    HasValidation: false,
    HasLogging: false);

  public static PipelineDefinition Create(EquatableArray<MiddlewareDefinition> middleware)
  {
    bool hasAuth = middleware.Any(m => m.Kind == MiddlewareKind.Authorization);
    bool hasValidation = middleware.Any(m => m.Kind == MiddlewareKind.Validation);
    bool hasLogging = middleware.Any(m => m.Kind == MiddlewareKind.Logging);

    return new PipelineDefinition(
      Middleware: middleware,
      HasAuthorization: hasAuth,
      HasValidation: hasValidation,
      HasLogging: hasLogging);
  }

  public static PipelineDefinition With(MiddlewareDefinition middleware)
    => Create([middleware]);

  public bool HasMiddleware => Middleware.Length > 0;

  public IEnumerable<MiddlewareDefinition> BeforeHandler =>
    Middleware.Where(m => m.ExecutionPhase == ExecutionPhase.Before);

  public IEnumerable<MiddlewareDefinition> AfterHandler =>
    Middleware.Where(m => m.ExecutionPhase == ExecutionPhase.After);

  public IEnumerable<MiddlewareDefinition> Wrapping =>
    Middleware.Where(m => m.ExecutionPhase == ExecutionPhase.Wrap);
}

public sealed record MiddlewareDefinition(
  string FullTypeName,
  MiddlewareKind Kind,
  ExecutionPhase ExecutionPhase,
  int Order,
  ImmutableDictionary<string, string>? Configuration)
{
  public static MiddlewareDefinition Create(
    string fullTypeName,
    MiddlewareKind kind = MiddlewareKind.Custom,
    ExecutionPhase phase = ExecutionPhase.Wrap,
    int order = 0,
    ImmutableDictionary<string, string>? configuration = null)
  {
    return new MiddlewareDefinition(
      FullTypeName: fullTypeName,
      Kind: kind,
      ExecutionPhase: phase,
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
