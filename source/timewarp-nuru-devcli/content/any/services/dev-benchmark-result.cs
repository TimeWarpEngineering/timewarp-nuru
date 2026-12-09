#region Purpose
// The machine-readable result of `dev benchmark run` and its JSON form,
// plus the JSON form of `dev benchmark list --json`.
#endregion
#region Design
// Written with Utf8JsonWriter, not a serializer context: the shape is small and fixed,
// and this stays AOT- and trim-safe in every consuming dev CLI without a
// JsonSerializerContext of its own. Property names are camelCase. Numbers are rounded
// to 4 decimal places. The schema id is "dev-benchmark/v1"; a breaking shape change
// bumps it.
//
// {
//   "schema": "dev-benchmark/v1",
//   "benchmark": "aot-startup",
//   "unit": "ms",
//   "base": { "ref": "origin/master", "commit": "<sha>", "dirty": false,
//             "median": 7.1, "mad": 0.2, "samples": 30 },
//   "head": { "ref": "HEAD", "commit": "<sha>", "dirty": true, ... },
//   "ratio": 0.9718,
//   "noiseBand": 0.0312,
//   "verdict": "noise"
// }
#endregion

namespace DevCli;

internal sealed record DevBenchmarkRevision(string Ref, string Commit, bool Dirty);

internal sealed record DevBenchmarkResult
(
  string Benchmark,
  string Unit,
  DevBenchmarkRevision BaseDevBenchmarkRevision,
  DevBenchmarkRevision HeadDevBenchmarkRevision,
  BenchmarkComparison ResultBenchmarkComparison
)
{
  public const string Schema = "dev-benchmark/v1";

  public string ToJson()
  {
    using MemoryStream memoryStream = new();
    using (System.Text.Json.Utf8JsonWriter utf8JsonWriter = new(memoryStream, new System.Text.Json.JsonWriterOptions { Indented = true }))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString("schema", Schema);
      utf8JsonWriter.WriteString("benchmark", Benchmark);
      utf8JsonWriter.WriteString("unit", Unit);
      WriteSide(utf8JsonWriter, "base", BaseDevBenchmarkRevision, ResultBenchmarkComparison.BaseBenchmarkSideStatistics);
      WriteSide(utf8JsonWriter, "head", HeadDevBenchmarkRevision, ResultBenchmarkComparison.HeadBenchmarkSideStatistics);
      utf8JsonWriter.WriteNumber("ratio", Round(ResultBenchmarkComparison.Ratio));
      utf8JsonWriter.WriteNumber("noiseBand", Round(ResultBenchmarkComparison.NoiseBand));
      utf8JsonWriter.WriteString("verdict", BenchmarkComparison.Format(ResultBenchmarkComparison.ComparisonBenchmarkVerdict));
      utf8JsonWriter.WriteEndObject();
    }

    return System.Text.Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  public string ToSummaryLine()
  {
    string medians = string.Create
    (
      System.Globalization.CultureInfo.InvariantCulture,
      $"{Benchmark}: base {ResultBenchmarkComparison.BaseBenchmarkSideStatistics.Median:0.###} {Unit}, head {ResultBenchmarkComparison.HeadBenchmarkSideStatistics.Median:0.###} {Unit}"
    );
    string ratio = string.Create
    (
      System.Globalization.CultureInfo.InvariantCulture,
      $"head/base {ResultBenchmarkComparison.Ratio:0.0000} (noise band ±{ResultBenchmarkComparison.NoiseBand * 100:0.0}%)"
    );
    return $"{medians}, {ratio} -> {BenchmarkComparison.Format(ResultBenchmarkComparison.ComparisonBenchmarkVerdict)}";
  }

  public static string ListToJson(IReadOnlyList<IDevBenchmark> benchmarks)
  {
    ArgumentNullException.ThrowIfNull(benchmarks);
    using MemoryStream memoryStream = new();
    using (System.Text.Json.Utf8JsonWriter utf8JsonWriter = new(memoryStream, new System.Text.Json.JsonWriterOptions { Indented = true }))
    {
      utf8JsonWriter.WriteStartArray();
      foreach (IDevBenchmark devBenchmark in benchmarks)
      {
        utf8JsonWriter.WriteStartObject();
        utf8JsonWriter.WriteString("name", devBenchmark.Name);
        utf8JsonWriter.WriteString("description", devBenchmark.Description);
        utf8JsonWriter.WriteString("unit", devBenchmark.Unit);
        utf8JsonWriter.WriteEndObject();
      }

      utf8JsonWriter.WriteEndArray();
    }

    return System.Text.Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  private static void WriteSide(System.Text.Json.Utf8JsonWriter utf8JsonWriter, string name, DevBenchmarkRevision devBenchmarkRevision, BenchmarkSideStatistics benchmarkSideStatistics)
  {
    utf8JsonWriter.WriteStartObject(name);
    utf8JsonWriter.WriteString("ref", devBenchmarkRevision.Ref);
    utf8JsonWriter.WriteString("commit", devBenchmarkRevision.Commit);
    utf8JsonWriter.WriteBoolean("dirty", devBenchmarkRevision.Dirty);
    utf8JsonWriter.WriteNumber("median", Round(benchmarkSideStatistics.Median));
    utf8JsonWriter.WriteNumber("mad", Round(benchmarkSideStatistics.Mad));
    utf8JsonWriter.WriteNumber("samples", benchmarkSideStatistics.Samples);
    utf8JsonWriter.WriteEndObject();
  }

  private static double Round(double value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);
}
