// ═══════════════════════════════════════════════════════════════════════════════
// LOGGING BEHAVIOR
// ═══════════════════════════════════════════════════════════════════════════════
// Request/response logging.

namespace PipelineCombined.Behaviors;

using TimeWarp.Nuru;
using static System.Console;

public sealed class LoggingBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    WriteLine($"[LOG] [{behaviorContext.CorrelationId[..8]}] {behaviorContext.CommandName} started");
    await proceed();
    WriteLine($"[LOG] [{behaviorContext.CorrelationId[..8]}] {behaviorContext.CommandName} completed");
  }
}
