#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that the shared `audit` route accepts --force and --verbose/-v (kanban task 601).
#endregion

#region Design
// - Guarded entirely by #if !JARIBU_MULTI: it maps AuditCommand, whose endpoint file is compiled into this directory's
//   standalone runfiles (devcli/Directory.Build.props) but not into the tests/ci-tests multi-mode assembly. It is
//   listed in CiTestExcludes and run by tests/ci-standalone/run-standalone-tests.cs.
// - Manual run: dotnet run --file tests/timewarp-nuru-tests/devcli/audit-02-endpoint.cs
// - This compilation registers no checks, so a parsed route prints the nothing-to-run line and exits 0; the options'
//   effect on checks and the pass cache is pinned in audit-03-pass-cache-and-subset.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class AuditEndpointTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<AuditEndpointTests>();

  public static async Task Audit_accepts_force_and_verbose()
  {
    await RunsCleanAsync(["audit", "--force", "--verbose"]);
  }

  public static async Task Audit_accepts_force_and_short_verbose()
  {
    await RunsCleanAsync(["audit", "--force", "-v"]);
  }

  public static async Task Audit_still_runs_with_no_options()
  {
    await RunsCleanAsync(["audit"]);
  }

  public static async Task Audit_help_lists_both_options()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map<AuditCommand>()
      .Build();

    await nuruApp.RunAsync(["audit", "--help"]);

    testTerminal.OutputContains("--force").ShouldBeTrue();
    testTerminal.OutputContains("--verbose").ShouldBeTrue();
  }

  private static async Task RunsCleanAsync(string[] args)
  {
    int originalExitCode = Environment.ExitCode;
    try
    {
      using TestTerminal testTerminal = new();
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map<AuditCommand>()
        .Build();

      int exitCode = await nuruApp.RunAsync(args);

      exitCode.ShouldBe(0);
      testTerminal.OutputContains(DevAuditRunner.NothingToRunLine).ShouldBeTrue();
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }
}

}
#endif
