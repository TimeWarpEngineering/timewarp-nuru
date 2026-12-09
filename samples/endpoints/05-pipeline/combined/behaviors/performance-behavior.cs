// ═══════════════════════════════════════════════════════════════════════════════
// PERFORMANCE BEHAVIOR
// ═══════════════════════════════════════════════════════════════════════════════
// Timing and slow command warnings.

namespace PipelineCombined.Behaviors;

using System.Diagnostics;
using TimeWarp.Nuru;
using static System.Console;

public sealed class PerformanceBehavior : INuruBehavior
{
  private const int Threshold = 500;

  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    Stopwatch sw = Stopwatch.StartNew();
    await proceed();
    sw.Stop();

    if (sw.ElapsedMilliseconds > Threshold)
      WriteLine($"[PERF] SLOW: {behaviorContext.CommandName} took {sw.ElapsedMilliseconds}ms");
    else
      WriteLine($"[PERF] {behaviorContext.CommandName} completed in {sw.ElapsedMilliseconds}ms");
  }
}
