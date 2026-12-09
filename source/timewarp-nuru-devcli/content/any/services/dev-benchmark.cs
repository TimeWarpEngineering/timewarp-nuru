#region Purpose
// The extension point for `dev benchmark`: one named benchmark a repo
// offers, and the prepared side (base or head) that takes one sample at a time.
#endregion
#region Design
// A repo implements IDevBenchmark in its own tools/dev-cli and registers it in
// DevBenchmarks.AddRepoBenchmarks (dev-benchmarks.cs). The shared endpoints own the
// `benchmark list` and `benchmark run` routes, so a repo never defines them.
//
// One benchmark definition serves both sides. `dev benchmark run --base <ref>` checks
// the base ref out into a temporary git worktree and calls PrepareAsync twice: once
// with that tree and once with the current working tree. The definition is the head's
// code, so it must build from any tree that has the paths it names; a base that lacks
// them fails PrepareAsync with a message saying so.
//
// A sample is a cost: lower is better (a wall time, nanoseconds per call, bytes).
// DevBenchmarkRunner interleaves base and head samples and compares medians; the
// benchmark never compares anything itself and never reads a stored number.

// Each side gets its own empty OutputDirectory outside the tree's sources, so base and head
// builds never write into each other or into the tree being measured. PrepareAsync throws
// InvalidOperationException with a full message when the tree cannot be built.
#endregion

namespace DevCli;

internal sealed record DevBenchmarkTree(string Label, string Root, string OutputDirectory);

internal interface IDevBenchmark
{
  string Name { get; }

  string Description { get; }

  string Unit { get; }

  ValueTask<IDevBenchmarkSide> PrepareAsync(DevBenchmarkTree devBenchmarkTree, CancellationToken cancellationToken);
}

internal interface IDevBenchmarkSide
{
  ValueTask<double> MeasureAsync(CancellationToken cancellationToken);
}
