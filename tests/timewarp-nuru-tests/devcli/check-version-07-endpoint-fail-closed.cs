#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that CheckVersionCommand fails closed on a NuGet outage and rejects an invalid --package id.
#endregion

#region Design
// Guarded ENTIRELY by #if !JARIBU_MULTI: CheckVersionCommand's endpoint file compiles here but not into the
// ci-tests multi-mode assembly, which collects endpoints globally, so multi-mode would fail
// with CS0246. CiTestExcludes lists this file; run-ci-tests.cs runs it in its second phase.
// - Runs from inside the repo, so Git.FindRoot() finds this worktree's source/Directory.Build.props and
//   PropsVersionReader.Read succeeds; the lookup itself is what must fail closed.
// - A version not on nuget.org where GitHub Packages answers 403 (a token without read:packages) is refused and must
//   never say "already released".
// - GitHub Packages lists versions newest first; nuget.org has nothing in that case.
// - The version used is a fixed prerelease, independent of the repo's real (possibly stable) version.
// - The service helper builds both feeds with a fake GitHub token: nuget.org requests go to one handler, the GitHub
//   Packages service index has the live shape, and flat-container requests go to the second handler or 404.
// - A fixed .timewarp/dev.jsonc lets a test choose the declared feeds instead of reading this repo's config, which
//   declares nuget.org only.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text;
using global::DevCli;

[TestTag("DevCli")]
public class CheckVersionEndpointFailClosedTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CheckVersionEndpointFailClosedTests>();

  public static async Task Nuget_outage_fails_closed_instead_of_reporting_safe()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
      RepoConfigService repoConfigService = new(testTerminal);
      PackableProjectService packableProjectService = new(testTerminal);

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, repoConfigService, packableProjectService);

      await handler.Handle(new CheckVersionCommand { Package = "TimeWarp.Nuru" }, CancellationToken.None);

      testTerminal.ErrorContains("NuGet lookup for 'TimeWarp.Nuru' failed").ShouldBeTrue();
      testTerminal.ErrorContains("refusing to report it as safe to release").ShouldBeTrue();
      testTerminal.OutputContains("safe to release").ShouldBeFalse();
      Environment.ExitCode.ShouldBe(1);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }

    await Task.CompletedTask;
  }

  public static async Task Invalid_package_id_is_rejected_before_lookup()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      using TestTerminal testTerminal = new();
      StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
      using NuGetVersionService nuGetVersionService = new(stubHandler);
      RepoConfigService repoConfigService = new(testTerminal);
      PackableProjectService packableProjectService = new(testTerminal);

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, repoConfigService, packableProjectService);

      await handler.Handle(new CheckVersionCommand { Package = "../evil" }, CancellationToken.None);

      testTerminal.ErrorContains("invalid NuGet package id(s)").ShouldBeTrue();
      Environment.ExitCode.ShouldBe(1);
      stubHandler.RequestCount.ShouldBe(0);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }

    await Task.CompletedTask;
  }

  public static async Task Not_found_for_every_package_reports_safe()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = TwoFeeds(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
      RepoConfigService repoConfigService = new(testTerminal);
      PackableProjectService packableProjectService = new(testTerminal);

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, repoConfigService, packableProjectService);

      await handler.Handle(new CheckVersionCommand { Package = "TimeWarp.Nuru" }, CancellationToken.None);

      testTerminal.OutputContains("safe to release").ShouldBeTrue();
      testTerminal.OutputContains("Latest NuGet version: (none)").ShouldBeTrue();
      testTerminal.OutputContains("prerelease increment").ShouldBeFalse();
      Environment.ExitCode.ShouldBe(0);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }

    await Task.CompletedTask;
  }

  public static async Task Token_without_packages_access_refuses_with_the_feed_message()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = TwoFeeds
      (
        _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        _ => new HttpResponseMessage(HttpStatusCode.Forbidden)
      );

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, new FixedConfig(BothFeeds), new PackableProjectService(testTerminal));

      await handler.Handle(new CheckVersionCommand { Package = "TimeWarp.Taratibu", SourceVersion = "1.0.0-beta.17" }, CancellationToken.None);

      testTerminal.ErrorContains("Error: GitHub Packages lookup for 'TimeWarp.Taratibu' failed (HTTP 403 Forbidden)").ShouldBeTrue();
      testTerminal.ErrorContains(NuGetVersionService.GitHubPackagesServiceIndexUrl).ShouldBeTrue();
      testTerminal.ErrorContains("gh auth refresh -h github.com -s read:packages").ShouldBeTrue();
      testTerminal.ErrorContains("packages: read").ShouldBeTrue();
      testTerminal.ErrorContains("already").ShouldBeFalse();
      testTerminal.OutputContains("already released").ShouldBeFalse();
      testTerminal.OutputContains("safe to release").ShouldBeFalse();
      Environment.ExitCode.ShouldBe(1);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }

  public static async Task Found_on_github_packages_only_is_already_released()
  {
    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Taratibu", SourceVersion = "1.0.0-beta.15" },
      (_ => new HttpResponseMessage(HttpStatusCode.NotFound), _ => VersionsResponse("1.0.0-beta.15", "1.0.0-beta.14")),
      testTerminal =>
      {
        testTerminal.OutputContains("Latest NuGet version: 1.0.0-beta.15").ShouldBeTrue();
        testTerminal.OutputContains("was already released").ShouldBeTrue();
        testTerminal.OutputContains("safe to release").ShouldBeFalse();
        Environment.ExitCode.ShouldBe(1);
      }
    );
  }

  public static async Task Behind_fails_even_without_strict_or_an_exact_match()
  {
    foreach (string latest in new[] { "1.0.0-beta.16", "1.0.0", "2.0.0-beta.1" })
    {
      await RunAsync
      (
        new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = "1.0.0-beta.15" },
        Versions(latest),
        testTerminal =>
        {
          testTerminal.ErrorContains($"behind the latest version {latest}").ShouldBeTrue();
          testTerminal.OutputContains("safe to release").ShouldBeFalse();
          Environment.ExitCode.ShouldBe(1);
        }
      );
    }
  }

  public static async Task Nuget_org_outage_aborts_the_release_with_the_lookup_reason()
  {
    using NuGetVersionService nuGetVersionService = TwoFeeds(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    using TestTerminal testTerminal = new();
    CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
    CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(
      null, "1.0.0", "TimeWarp.Nuru", PackageFeedsResolver.Resolve("nuget.org"), CancellationToken.None);

    checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.LookupFailed);
    string reason = checkVersionResult.AbortReason!;
    reason.ShouldContain("nuget.org");
    ReleasePipeline.CheckVersionGate(testTerminal, checkVersionResult, null).ShouldBe(reason);
    testTerminal.ErrorContains("Error: NuGet lookup").ShouldBeTrue();
    testTerminal.ErrorContains("Error: Error:").ShouldBeFalse();
  }

  public static async Task Only_the_pinned_version_can_resume_to_push_missing_symbols()
  {
    const string Version = "1.0.0-beta.15";
    foreach (string? pinnedVersion in new string?[] { Version, null, "1.0.0-beta.14" })
    {
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = TwoFeeds(_ => VersionsResponse(Version));
      CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
      CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(null, Version, "TimeWarp.Nuru", PackageFeedsResolver.Resolve(null), CancellationToken.None);
      checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.AlreadyReleased);
      string? reason = ReleasePipeline.CheckVersionGate(testTerminal, checkVersionResult, pinnedVersion);
      reason.ShouldBe(pinnedVersion == Version ? null : "version already released");
      testTerminal.OutputContains("missing symbols").ShouldBe(pinnedVersion == Version);
      testTerminal.OutputContains("Bump the version").ShouldBe(pinnedVersion != Version);
    }
  }

  public static async Task Behind_precedes_a_pinned_retry_even_when_every_package_has_the_version()
  {
    using TestTerminal testTerminal = new();
    using NuGetVersionService nuGetVersionService = TwoFeeds(
      _ => VersionsResponse("1.0.0"), _ => VersionsResponse("2.0.0", "1.0.0"));
    CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
    CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(null, "1.0.0", "A,B", PackageFeedsResolver.Resolve(BothFeeds), CancellationToken.None);
    checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.Behind);
    ReleasePipeline.CheckVersionGate(testTerminal, checkVersionResult, "1.0.0")!.ShouldContain("behind");
    testTerminal.OutputContains("missing symbols").ShouldBeFalse();
  }

  public static async Task Distance_zero_keeps_the_already_released_failure()
  {
    string source = ReadSourceVersion();
    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = source },
      Versions(source),
      testTerminal =>
      {
        testTerminal.OutputContains("was already released").ShouldBeTrue();
        testTerminal.OutputContains("Bump the version before releasing.").ShouldBeTrue();
        testTerminal.OutputContains(PrereleaseDistance.FormatDistanceLine(0, source)).ShouldBeTrue();
        testTerminal.OutputContains("never released").ShouldBeFalse();
        testTerminal.OutputContains("safe to release").ShouldBeFalse();
        Environment.ExitCode.ShouldBe(1);
      }
    );

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", Strict = true, SourceVersion = source },
      Versions(source),
      testTerminal =>
      {
        testTerminal.OutputContains("was already released").ShouldBeTrue();
        testTerminal.OutputContains("never released").ShouldBeFalse();
        Environment.ExitCode.ShouldBe(1);
      }
    );
  }

  public static async Task Distance_one_prints_the_line_without_a_warning()
  {
    string source = ReadSourceVersion();
    int number = ReadPrereleaseNumber(source);
    string latest = WithPrereleaseNumber(source, number - 1);
    PrereleaseDistance.TryGetIncrements(source, latest).ShouldBe(1);
    string distanceLine = PrereleaseDistance.FormatDistanceLine(1, latest);

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = source },
      Versions(latest),
      testTerminal =>
      {
        testTerminal.OutputContains(distanceLine).ShouldBeTrue();
        testTerminal.OutputContains("never released").ShouldBeFalse();
        testTerminal.OutputContains("safe to release").ShouldBeTrue();
        Environment.ExitCode.ShouldBe(0);
      }
    );

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", Strict = true, SourceVersion = source },
      Versions(latest),
      _ => Environment.ExitCode.ShouldBe(0)
    );
  }

  public static async Task Distance_above_one_warns_and_strict_exits_non_zero()
  {
    string source = ReadSourceVersion();
    int number = ReadPrereleaseNumber(source);
    number.ShouldBeGreaterThanOrEqualTo(5);
    string latest = WithPrereleaseNumber(source, number - 5);
    int increments = PrereleaseDistance.TryGetIncrements(source, latest) ?? -1;
    increments.ShouldBe(5);
    string distanceLine = PrereleaseDistance.FormatDistanceLine(increments, latest);
    string warning = PrereleaseDistance.FormatSkippedReleaseWarning(increments) ?? "";

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = source },
      Versions(latest),
      testTerminal =>
      {
        int sourceAt = testTerminal.Output.IndexOf("Version in source", StringComparison.Ordinal);
        int latestAt = testTerminal.Output.IndexOf("Latest NuGet version", StringComparison.Ordinal);
        int distanceAt = testTerminal.Output.IndexOf(distanceLine, StringComparison.Ordinal);
        sourceAt.ShouldBeGreaterThanOrEqualTo(0);
        latestAt.ShouldBeGreaterThan(sourceAt);
        distanceAt.ShouldBeGreaterThan(latestAt);
        testTerminal.OutputContains(warning).ShouldBeTrue();
        testTerminal.OutputContains("safe to release").ShouldBeTrue();
        testTerminal.OutputContains("was already released").ShouldBeFalse();
        Environment.ExitCode.ShouldBe(0);
      }
    );

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", Strict = true, SourceVersion = source },
      Versions(latest),
      testTerminal =>
      {
        testTerminal.OutputContains(warning).ShouldBeTrue();
        testTerminal.OutputContains("safe to release").ShouldBeTrue();
        Environment.ExitCode.ShouldBe(1);
      }
    );
  }

  public static async Task Mismatched_shape_prints_both_versions_and_skips_the_distance()
  {
    string source = ReadSourceVersion();
    const string Latest = "1.0.0";
    PrereleaseDistance.TryGetIncrements(source, Latest).ShouldBeNull();

    await RunAsync
    (
      new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = source },
      Versions(Latest),
      testTerminal =>
      {
        testTerminal.OutputContains($"Version in source: {source}").ShouldBeTrue();
        testTerminal.OutputContains($"Latest NuGet version: {Latest}").ShouldBeTrue();
        testTerminal.OutputContains("prerelease increment").ShouldBeFalse();
        testTerminal.OutputContains("never released").ShouldBeFalse();
        testTerminal.OutputContains("safe to release").ShouldBeTrue();
        Environment.ExitCode.ShouldBe(0);
      }
    );
  }

  private static string ReadSourceVersion()
  {
    const string Source = "3.0.0-beta.80";
    PrereleaseDistance.TryGetIncrements(Source, Source).ShouldBe(0);
    return Source;
  }

  private static int ReadPrereleaseNumber(string version)
  {
    int plus = version.IndexOf('+');
    string noBuild = plus >= 0 ? version[..plus] : version;
    int dash = noBuild.IndexOf('-');
    string prerelease = noBuild[(dash + 1)..];
    string numberText = prerelease[(prerelease.LastIndexOf('.') + 1)..];
    return int.Parse(numberText, CultureInfo.InvariantCulture);
  }

  private static string WithPrereleaseNumber(string version, int number)
  {
    int plus = version.IndexOf('+');
    string noBuild = plus >= 0 ? version[..plus] : version;
    int dash = noBuild.IndexOf('-');
    string prerelease = noBuild[(dash + 1)..];
    int dot = prerelease.LastIndexOf('.');
    return $"{noBuild[..(dash + 1)]}{prerelease[..(dot + 1)]}{number.ToString(CultureInfo.InvariantCulture)}";
  }

  private static (Func<HttpRequestMessage, HttpResponseMessage> NuGetOrg, Func<HttpRequestMessage, HttpResponseMessage>? GitHubPackages) Versions(string version) =>
    (_ => VersionsResponse(version), null);

  private static HttpResponseMessage VersionsResponse(params string[] versions) =>
    new(HttpStatusCode.OK)
    {
      Content = new StringContent($"{{\"versions\":[{string.Join(",", versions.Select(v => $"\"{v}\""))}]}}", Encoding.UTF8, "application/json")
    };

  private static NuGetVersionService TwoFeeds
  (
    Func<HttpRequestMessage, HttpResponseMessage> nuGetOrg,
    Func<HttpRequestMessage, HttpResponseMessage>? gitHubPackages = null
  )
  {
    StubHandler stubHandler = new(httpRequestMessage =>
    {
      if (httpRequestMessage.RequestUri!.Host == "api.nuget.org")
      {
        return nuGetOrg(httpRequestMessage);
      }

      if (httpRequestMessage.RequestUri.ToString() == NuGetVersionService.GitHubPackagesServiceIndexUrl)
      {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
          Content = new StringContent("{\"version\":\"3.0.0-beta.1\",\"resources\":[{\"@id\":\"https://nuget.pkg.github.com/TimeWarpEngineering/download\",\"@type\":\"PackageBaseAddress/3.0.0\"}]}", Encoding.UTF8, "application/json")
        };
      }

      return gitHubPackages?.Invoke(httpRequestMessage) ?? new HttpResponseMessage(HttpStatusCode.NotFound);
    });

    return new NuGetVersionService(stubHandler, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential("ghs_fake", "GITHUB_TOKEN")));
  }

  private static async Task RunAsync
  (
    CheckVersionCommand checkVersionCommand,
    (Func<HttpRequestMessage, HttpResponseMessage> NuGetOrg, Func<HttpRequestMessage, HttpResponseMessage>? GitHubPackages) feeds,
    Action<TestTerminal> assert
  )
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = TwoFeeds(feeds.NuGetOrg, feeds.GitHubPackages);
      CheckVersionCommand.Handler commandHandler = new
      (
        testTerminal,
        nuGetVersionService,
        new FixedConfig(BothFeeds),
        new PackableProjectService(testTerminal)
      );

      await commandHandler.Handle(checkVersionCommand, CancellationToken.None);
      assert(testTerminal);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }

  private const string BothFeeds = "nuget.org,github-packages";

  private sealed class FixedConfig : IRepoConfigService
  {
    private readonly RepoConfig RepoConfig;

    public FixedConfig(string? feeds)
    {
      RepoConfig = new RepoConfig { CheckVersionConfig = new CheckVersionConfig { Feeds = feeds } };
    }

    public FixedConfig(RepoConfig repoConfig)
    {
      RepoConfig = repoConfig;
    }

    public ValueTask<RepoConfig> GetConfigAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(RepoConfig);
  }

  private sealed class StubHandler : HttpMessageHandler
  {
    private readonly Func<HttpRequestMessage, HttpResponseMessage> Factory;

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory)
    {
      Factory = factory;
    }

    public int RequestCount { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      RequestCount++;
      return Task.FromResult(Factory(request));
    }
  }
}

}
#endif
