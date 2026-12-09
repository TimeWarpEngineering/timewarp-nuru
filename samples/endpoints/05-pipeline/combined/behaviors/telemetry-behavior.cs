// ═══════════════════════════════════════════════════════════════════════════════
// DISTRIBUTED TELEMETRY BEHAVIOR
// ═══════════════════════════════════════════════════════════════════════════════
// OpenTelemetry-compatible distributed tracing.

namespace PipelineCombined.Behaviors;

using System.Diagnostics;
using TimeWarp.Nuru;

public sealed class DistributedTelemetryBehavior : INuruBehavior
{
  private static readonly ActivitySource Source = new("Nuru.CompletePipeline");

  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    using Activity? activity = Source.StartActivity($"nuru.{behaviorContext.CommandName}");
    activity?.SetTag("command", behaviorContext.CommandName);
    activity?.SetTag("correlation", behaviorContext.CorrelationId);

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
