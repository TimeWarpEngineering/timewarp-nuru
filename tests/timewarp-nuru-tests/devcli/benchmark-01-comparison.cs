#!/usr/bin/env -S dotnet --

#region Purpose
// Pins BenchmarkComparison, the statistics behind `dev benchmark run` (kanban task 578):
// median and MAD, the head/base ratio, the noise band (floor and spread-driven), the
// win / noise / regression boundaries, and the refusals.
#endregion

#region Design
// - The median is robust to an outlier: deviations 2, 1, 0, 1, 97 around a median of 3 give a MAD of 1.
// - The noise band is 3 * 1.2533 * sqrt(2 * spread^2 / n) where spread is the relative MAD (base median 100, MAD 10
//   gives 0.14826); with n = 5 the band is about 0.3527, so a 10% slowdown inside it is noise, not a regression.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class BenchmarkComparisonTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<BenchmarkComparisonTests>();

  public static async Task Median_takes_the_middle_value_or_the_mean_of_the_middle_two()
  {
    BenchmarkComparison.Median([5, 1, 3]).ShouldBe(3);
    BenchmarkComparison.Median([4, 1, 3, 2]).ShouldBe(2.5);
    BenchmarkComparison.Median([7]).ShouldBe(7);

    await Task.CompletedTask;
  }

  public static async Task Mad_is_the_median_of_absolute_deviations_from_the_median()
  {
    BenchmarkComparison.MedianAbsoluteDeviation([1, 2, 3, 4, 100]).ShouldBe(1);

    await Task.CompletedTask;
  }

  public static async Task Identical_quiet_sides_are_noise_at_the_floor()
  {
    double[] samples = [10, 10, 10, 10, 10];

    BenchmarkComparison benchmarkComparison = BenchmarkComparison.Compare(samples, samples);

    benchmarkComparison.Ratio.ShouldBe(1);
    benchmarkComparison.NoiseBand.ShouldBe(BenchmarkComparison.DefaultNoiseFloor);
    benchmarkComparison.ComparisonBenchmarkVerdict.ShouldBe(BenchmarkVerdict.Noise);
    benchmarkComparison.BaseBenchmarkSideStatistics.Samples.ShouldBe(5);
    benchmarkComparison.HeadBenchmarkSideStatistics.Median.ShouldBe(10);

    await Task.CompletedTask;
  }

  public static async Task Head_faster_beyond_the_band_is_a_win()
  {
    BenchmarkComparison benchmarkComparison = BenchmarkComparison.Compare([10, 10, 10], [9, 9, 9]);

    benchmarkComparison.Ratio.ShouldBe(0.9, 1e-12);
    benchmarkComparison.ComparisonBenchmarkVerdict.ShouldBe(BenchmarkVerdict.Win);
    BenchmarkComparison.Format(benchmarkComparison.ComparisonBenchmarkVerdict).ShouldBe("win");

    await Task.CompletedTask;
  }

  public static async Task Head_slower_beyond_the_band_is_a_regression()
  {
    BenchmarkComparison benchmarkComparison = BenchmarkComparison.Compare([10, 10, 10], [11, 11, 11]);

    benchmarkComparison.Ratio.ShouldBe(1.1, 1e-12);
    benchmarkComparison.ComparisonBenchmarkVerdict.ShouldBe(BenchmarkVerdict.Regression);
    BenchmarkComparison.Format(benchmarkComparison.ComparisonBenchmarkVerdict).ShouldBe("regression");

    await Task.CompletedTask;
  }

  public static async Task Spread_widens_the_band_past_the_floor()
  {
    double[] samples = [80, 90, 100, 110, 120];

    BenchmarkComparison benchmarkComparison = BenchmarkComparison.Compare(samples, samples);

    double spread = BenchmarkComparison.MadToSigma * 10 / 100;
    double expected = BenchmarkComparison.StandardErrors * BenchmarkComparison.MedianStandardErrorFactor *
      Math.Sqrt(2 * spread * spread / 5);
    benchmarkComparison.NoiseBand.ShouldBe(expected, 1e-12);
    benchmarkComparison.NoiseBand.ShouldBeGreaterThan(BenchmarkComparison.DefaultNoiseFloor);

    BenchmarkComparison slowerBenchmarkComparison = BenchmarkComparison.Compare(samples, [88, 99, 110, 121, 132]);
    slowerBenchmarkComparison.Ratio.ShouldBe(1.1, 1e-12);
    slowerBenchmarkComparison.ComparisonBenchmarkVerdict.ShouldBe(BenchmarkVerdict.Noise);

    await Task.CompletedTask;
  }

  public static async Task Classify_is_noise_on_the_band_edge_and_outside_it_beyond()
  {
    BenchmarkComparison.Classify(0.95, 0.05).ShouldBe(BenchmarkVerdict.Noise);
    BenchmarkComparison.Classify(0.949, 0.05).ShouldBe(BenchmarkVerdict.Win);
    BenchmarkComparison.Classify(1.05, 0.05).ShouldBe(BenchmarkVerdict.Noise);
    BenchmarkComparison.Classify(1.051, 0.05).ShouldBe(BenchmarkVerdict.Regression);
    BenchmarkComparison.Format(BenchmarkVerdict.Noise).ShouldBe("noise");

    await Task.CompletedTask;
  }

  public static async Task Noise_floor_is_configurable()
  {
    BenchmarkComparison.Compare([10, 10, 10], [10.3, 10.3, 10.3], noiseFloor: 0.02).ComparisonBenchmarkVerdict
      .ShouldBe(BenchmarkVerdict.Regression);
    BenchmarkComparison.Compare([10, 10, 10], [10.3, 10.3, 10.3], noiseFloor: 0.05).ComparisonBenchmarkVerdict
      .ShouldBe(BenchmarkVerdict.Noise);

    await Task.CompletedTask;
  }

  public static async Task Refuses_empty_negative_and_zero_base_input()
  {
    Should.Throw<ArgumentException>(() => BenchmarkComparison.Compare([], [1]));
    Should.Throw<ArgumentException>(() => BenchmarkComparison.Compare([1], []));
    Should.Throw<ArgumentException>(() => BenchmarkComparison.Compare([1, -1, 1], [1]));
    Should.Throw<ArgumentException>(() => BenchmarkComparison.Compare([1, double.NaN, 1], [1]));
    Should.Throw<ArgumentException>(() => BenchmarkComparison.Compare([1], [1], noiseFloor: 1));
    Should.Throw<InvalidOperationException>(() => BenchmarkComparison.Compare([0, 0, 0], [1]));

    await Task.CompletedTask;
  }
}

}
