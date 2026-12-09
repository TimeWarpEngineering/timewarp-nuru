#region Purpose
// Pure statistics for `dev benchmark run`: the median and MAD of each
// side, the head/base ratio, the noise band, and the win / noise / regression verdict.
#endregion
#region Design
// Medians and the median absolute deviation (MAD), not means and standard deviations:
// one descheduled run on a shared CI runner must not move the answer.
//
//   spread(side) = 1.4826 * MAD / median          robust relative spread (a CV that
//                                                 equals stddev/mean for normal data)
//   ratio        = median(head) / median(base)    below 1 is faster, above 1 slower
//   noiseBand    = max(noiseFloor,
//                      3 * 1.2533 * sqrt(spread(base)^2 / n(base)
//                                      + spread(head)^2 / n(head)))
//
// 1.2533 * spread / sqrt(n) is the relative standard error of a median, so the band is
// three standard errors of the relative difference between the two medians. The floor
// of 2% by default keeps two very quiet sides from calling a 0.5% change a win.
//
//   ratio < 1 - noiseBand  -> win
//   ratio > 1 + noiseBand  -> regression
//   otherwise              -> noise
//
// Both sides are measured in the same run on the same machine, so the ratio cancels
// the machine; no stored absolute number is involved.

// Compare throws ArgumentException when a side has no samples, a sample is negative or not
// finite, or the floor is out of range, and InvalidOperationException when the base median is
// zero, because there is then no ratio.
#endregion

namespace DevCli;

internal enum BenchmarkVerdict
{
  Win,

  Noise,

  Regression
}

internal readonly record struct BenchmarkSideStatistics(double Median, double Mad, int Samples)
{
  public double RelativeSpread => Median == 0 ? 0 : BenchmarkComparison.MadToSigma * Mad / Median;
}

internal sealed record BenchmarkComparison
(
  BenchmarkSideStatistics BaseBenchmarkSideStatistics,
  BenchmarkSideStatistics HeadBenchmarkSideStatistics,
  double Ratio,
  double NoiseBand,
  BenchmarkVerdict ComparisonBenchmarkVerdict
)
{
  public const double DefaultNoiseFloor = 0.02;

  public const double MadToSigma = 1.4826;

  public const double MedianStandardErrorFactor = 1.2533;

  public const double StandardErrors = 3.0;

  public static BenchmarkComparison Compare
  (
    IReadOnlyList<double> baseSamples,
    IReadOnlyList<double> headSamples,
    double noiseFloor = DefaultNoiseFloor
  )
  {
    ArgumentNullException.ThrowIfNull(baseSamples);
    ArgumentNullException.ThrowIfNull(headSamples);
    if (double.IsNaN(noiseFloor) || noiseFloor < 0 || noiseFloor >= 1)
    {
      throw new ArgumentException("The noise floor must be at least 0 and below 1.", nameof(noiseFloor));
    }

    BenchmarkSideStatistics baseBenchmarkSideStatistics = Summarize(baseSamples, nameof(baseSamples));
    BenchmarkSideStatistics headBenchmarkSideStatistics = Summarize(headSamples, nameof(headSamples));
    if (baseBenchmarkSideStatistics.Median == 0)
    {
      throw new InvalidOperationException("The base median is 0, so head/base has no ratio. Measure a cost that is above zero.");
    }

    double ratio = headBenchmarkSideStatistics.Median / baseBenchmarkSideStatistics.Median;
    double standardError = MedianStandardErrorFactor * Math.Sqrt
    (
      (Square(baseBenchmarkSideStatistics.RelativeSpread) / baseBenchmarkSideStatistics.Samples) +
      (Square(headBenchmarkSideStatistics.RelativeSpread) / headBenchmarkSideStatistics.Samples)
    );
    double noiseBand = Math.Max(noiseFloor, StandardErrors * standardError);
    return new BenchmarkComparison(baseBenchmarkSideStatistics, headBenchmarkSideStatistics, ratio, noiseBand, Classify(ratio, noiseBand));
  }

  public static BenchmarkVerdict Classify(double ratio, double noiseBand)
  {
    if (ratio < 1 - noiseBand)
    {
      return BenchmarkVerdict.Win;
    }

    return ratio > 1 + noiseBand ? BenchmarkVerdict.Regression : BenchmarkVerdict.Noise;
  }

  public static string Format(BenchmarkVerdict benchmarkVerdict) => benchmarkVerdict switch
  {
    BenchmarkVerdict.Win => "win",
    BenchmarkVerdict.Noise => "noise",
    BenchmarkVerdict.Regression => "regression",
    _ => throw new ArgumentOutOfRangeException(nameof(benchmarkVerdict), benchmarkVerdict, null)
  };

  public static double Median(IReadOnlyList<double> values)
  {
    ArgumentNullException.ThrowIfNull(values);
    if (values.Count == 0)
    {
      throw new ArgumentException("There are no values.", nameof(values));
    }

    double[] sorted = [.. values];
    Array.Sort(sorted);
    int middle = sorted.Length / 2;
    return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
  }

  public static double MedianAbsoluteDeviation(IReadOnlyList<double> values)
  {
    double median = Median(values);
    return Median([.. values.Select(value => Math.Abs(value - median))]);
  }

  private static BenchmarkSideStatistics Summarize(IReadOnlyList<double> samples, string parameterName)
  {
    if (samples.Count == 0)
    {
      throw new ArgumentException("A side has no samples.", parameterName);
    }

    if (samples.Any(sample => double.IsNaN(sample) || double.IsInfinity(sample) || sample < 0))
    {
      throw new ArgumentException("A sample is negative or not a finite number.", parameterName);
    }

    return new BenchmarkSideStatistics(Median(samples), MedianAbsoluteDeviation(samples), samples.Count);
  }

  private static double Square(double value) => value * value;
}
