#region Purpose
// Pipeline behavior that wraps every command in an OpenTelemetry span and records metrics.
#endregion

#region Design
// One shared ActivitySource and Meter named TimeWarp.Nuru.Behavior, which the generated OTLP
// setup subscribes to. UseTelemetry registers it as the outermost behavior exactly once, so
// every command span encloses the other behaviors. Failures record error.type only, never the
// message: exception text can embed argv or secrets and must not leave the process over OTLP.
// Count each invocation before dispatch so failed commands contribute to both invocations and errors.
// Static instruments are shared across calls. Only a command without an ambient activity reads TRACEPARENT.
// Adding AddBehavior(typeof(TelemetryBehavior)) on top of UseTelemetry does not create a second span. The
// span is a child of Activity.Current when the caller has one. OTLP sinks must still be trusted (see
// NuruTelemetryOptions.OtlpEndpoint).
#endregion

namespace TimeWarp.Nuru;

public sealed class TelemetryBehavior : INuruBehavior
{
  private static readonly ActivitySource ActivitySource = new("TimeWarp.Nuru.Behavior", "1.0.0");
  private static readonly Meter Meter = new("TimeWarp.Nuru.Behavior", "1.0.0");
  private static readonly Counter<int> CommandsInvokedCounter = Meter.CreateCounter<int>("nuru.behavior.commands.invoked", "{commands}", "Number of commands executed");
  private static readonly Counter<int> CommandsErroredCounter = Meter.CreateCounter<int>("nuru.behavior.commands.errors", "{errors}", "Number of failed commands");
  private static readonly Histogram<double> CommandDurationHistogram = Meter.CreateHistogram<double>("nuru.behavior.commands.duration", "ms", "Command execution duration in milliseconds");

  private static ActivityContext GetRemoteParent()
  {
    if (Activity.Current is not null)
      return default;

    string? traceParent = Environment.GetEnvironmentVariable("TRACEPARENT");
    if (string.IsNullOrEmpty(traceParent))
      return default;

    string? traceState = Environment.GetEnvironmentVariable("TRACESTATE");
    return ActivityContext.TryParse(traceParent, traceState, isRemote: true, out ActivityContext activityContext)
      && activityContext.TraceId != default && activityContext.SpanId != default
      ? activityContext
      : default;
  }

  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    ArgumentNullException.ThrowIfNull(proceed);
    ArgumentNullException.ThrowIfNull(behaviorContext);

    using Activity? activity = ActivitySource.StartActivity(behaviorContext.CommandName, ActivityKind.Internal, GetRemoteParent());
    activity?.SetTag("command.type", behaviorContext.CommandTypeName);
    activity?.SetTag("command.name", behaviorContext.CommandName);

    CommandsInvokedCounter.Add(1, new KeyValuePair<string, object?>("command", behaviorContext.CommandName));
    Stopwatch stopwatch = Stopwatch.StartNew();

    try
    {
      await proceed().ConfigureAwait(false);

      stopwatch.Stop();
      activity?.SetStatus(ActivityStatusCode.Ok);

      CommandDurationHistogram.Record(stopwatch.Elapsed.TotalMilliseconds,
        new KeyValuePair<string, object?>("command", behaviorContext.CommandName),
        new KeyValuePair<string, object?>("status", "ok"));
    }
    catch (Exception exception)
    {
      stopwatch.Stop();

      activity?.SetStatus(ActivityStatusCode.Error);
      activity?.SetTag("error.type", exception.GetType().Name);

      CommandsErroredCounter.Add(1,
        new KeyValuePair<string, object?>("command", behaviorContext.CommandName),
        new KeyValuePair<string, object?>("error.type", exception.GetType().Name));

      CommandDurationHistogram.Record(stopwatch.Elapsed.TotalMilliseconds,
        new KeyValuePair<string, object?>("command", behaviorContext.CommandName),
        new KeyValuePair<string, object?>("status", "error"));

      throw;
    }
  }
}
