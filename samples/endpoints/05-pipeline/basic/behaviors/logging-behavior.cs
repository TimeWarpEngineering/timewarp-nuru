// ═══════════════════════════════════════════════════════════════════════════════
// LOGGING BEHAVIOR
// ═══════════════════════════════════════════════════════════════════════════════
// Logs request entry and exit. Demonstrates before/after pattern.

namespace PipelineBasic.Behaviors;

using TimeWarp.Nuru;
using static System.Console;

public sealed class LoggingBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Handling {behaviorContext.CommandName}");

    try
    {
      await proceed();
      WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Completed {behaviorContext.CommandName}");
    }
    catch (Exception ex)
    {
      WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Error handling {behaviorContext.CommandName}: {ex.Message}");
      throw;
    }
  }
}
