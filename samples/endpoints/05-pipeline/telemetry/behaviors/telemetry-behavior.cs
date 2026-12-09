// ═══════════════════════════════════════════════════════════════════════════════
// TELEMETRY BEHAVIOR
// ═══════════════════════════════════════════════════════════════════════════════
// OpenTelemetry-compatible distributed tracing with Activity spans.

namespace PipelineTelemetry.Behaviors;

using System.Diagnostics;
using TimeWarp.Nuru;

public sealed class TelemetryBehavior : INuruBehavior
{
  private static readonly ActivitySource ActivitySource = new("TimeWarp.Nuru.Samples");

  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    string activityName = $"nuru.command.{behaviorContext.CommandName}";

    using Activity? activity = ActivitySource.StartActivity(activityName, ActivityKind.Server);

    if (activity != null)
    {
      activity.SetTag("nuru.command.name", behaviorContext.CommandName);
      activity.SetTag("nuru.correlation.id", behaviorContext.CorrelationId);
      activity.SetTag("nuru.command.type", behaviorContext.Command?.GetType().Name ?? "unknown");
    }

    try
    {
      await proceed();
      activity?.SetStatus(ActivityStatusCode.Ok);
    }
    catch (Exception)
    {
      activity?.SetStatus(ActivityStatusCode.Error);
      throw;
    }
  }
}
