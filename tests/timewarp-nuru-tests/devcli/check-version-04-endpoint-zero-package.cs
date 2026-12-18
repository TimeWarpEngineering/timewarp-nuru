#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that CheckVersionCommand rejects a delimiter-only --package value instead of classifying zero
// packages (task 458-005).
#endregion

#region Design
// - Guarded entirely by #if !JARIBU_MULTI: CheckVersionCommand's endpoint file compiles here but not into the
//   tests/ci-tests multi-mode assembly, which collects endpoints globally; without the guard multi-mode would fail
//   with CS0246. Listed in CiTestExcludes and run by the run-ci-tests.cs second phase. Manual:
//   dotnet run tests/timewarp-nuru-tests/devcli/check-version-04-endpoint-zero-package.cs
// - A delimiter-only --package value (",") used to split to zero packages and reach
//   PublishStateClassifier.Classify(0, 0), which throws; the zero count now routes to the friendly no-packages error.
//   The test drives the real CheckVersionCommand.Handler so the wiring is covered, not just the classifier.
// - The packages.Count == 0 guard fires before any HTTP call, so a real NuGetVersionService and RepoConfigService are
//   safe to construct. An explicit --package value that parses to zero packages is still an explicit override; the
//   Handler does not fall through to deriving packable projects, so no `dotnet msbuild` runs.
// - Environment.ExitCode is reset afterwards so the passing test does not make the standalone runfile exit non-zero.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class CheckVersionEndpointZeroPackageTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CheckVersionEndpointZeroPackageTests>();

  public static async Task Delimiter_only_package_input_prints_friendly_error_and_sets_exit_code_1()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      RepoConfigService repoConfigService = new(testTerminal);
      PackableProjectService packableProjectService = new(testTerminal);

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, repoConfigService, packableProjectService);

      await handler.Handle(new CheckVersionCommand { Package = "," }, CancellationToken.None);

      testTerminal.ErrorContains("no packable projects found under source/ and no packages configured").ShouldBeTrue();
      Environment.ExitCode.ShouldBe(1);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }

    await Task.CompletedTask;
  }
}

}
#endif
