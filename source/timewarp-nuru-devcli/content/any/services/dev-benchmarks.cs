#region Purpose
// The registry `dev benchmark list` and `dev benchmark run` read from.
#endregion
#region Design
// Same shape as DevAuditChecks (dev-audit-checks.cs): a partial method, not DI or
// reflection. DevCli is a source-only package, so this class compiles into the
// consuming dev CLI's own assembly. A repo with benchmarks adds, in its tools/dev-cli:
//
//   internal static partial class DevBenchmarks
//   {
//     static partial void AddRepoBenchmarks(List<IDevBenchmark> benchmarks) =>
//       benchmarks.Add(new MyBenchmark());
//   }
//
// A repo without benchmarks writes nothing and the call compiles away; `dev benchmark
// list` then prints nothing, which means the repo does not take part in a perf sweep.
#endregion

namespace DevCli;

internal static partial class DevBenchmarks
{
  public static IReadOnlyList<IDevBenchmark> All()
  {
    List<IDevBenchmark> benchmarks = [];
    AddRepoBenchmarks(benchmarks);
    return benchmarks;
  }

  public static IDevBenchmark? Find(IReadOnlyList<IDevBenchmark> benchmarks, string name)
  {
    ArgumentNullException.ThrowIfNull(benchmarks);
    return benchmarks.FirstOrDefault(devBenchmark => string.Equals(devBenchmark.Name, name, StringComparison.OrdinalIgnoreCase));
  }

  public static string FormatListLine(IDevBenchmark devBenchmark)
  {
    ArgumentNullException.ThrowIfNull(devBenchmark);
    return $"{devBenchmark.Name}\t[{devBenchmark.Unit}] {devBenchmark.Description}";
  }

  static partial void AddRepoBenchmarks(List<IDevBenchmark> benchmarks);
}
