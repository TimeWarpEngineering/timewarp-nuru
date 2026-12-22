#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that CheckVersionCommand honors the declared feeds: a nuget.org-only config never contacts GitHub
// Packages, and an unknown feed name fails before any request.
#endregion

#region Design
// Guarded ENTIRELY by #if !JARIBU_MULTI: CheckVersionCommand's endpoint file compiles here but not into the
// ci-tests multi-mode assembly, which collects endpoints globally, so multi-mode would fail
// with CS0246. CiTestExcludes lists this file; run-ci-tests.cs runs it in its second phase.
// - A fixed .timewarp/dev.jsonc lets a test choose the declared feeds instead of reading this repo's config, which
//   declares nuget.org only.
// - The failing shape is a package not on nuget.org with no token. With the default feed set (no feeds key, or no
//   section at all) the gate says safe to release and never asks GitHub Packages or a credential source.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCliFeeds
{

using global::DevCli;

[TestTag("DevCli")]
public class CheckVersionEndpointDeclaredFeedsTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CheckVersionEndpointDeclaredFeedsTests>();

  public static async Task Nuget_org_only_config_never_contacts_github_packages()
  {
    foreach (RepoConfig repoConfig in new[]
    {
      new RepoConfig(),
      new RepoConfig { CheckVersionConfig = new CheckVersionConfig { Packages = "TimeWarp.Mediator" } },
      new RepoConfig { CheckVersionConfig = new CheckVersionConfig { Feeds = "nuget.org" } }
    })
    {
      int originalExitCode = Environment.ExitCode;

      try
      {
        Environment.ExitCode = 0;

        int credentialCalls = 0;
        List<Uri> requests = [];
        using TestTerminal testTerminal = new();
        using NuGetVersionService nuGetVersionService = new
        (
          new StubHandler(httpRequestMessage =>
          {
            requests.Add(httpRequestMessage.RequestUri!);
            return new HttpResponseMessage(HttpStatusCode.NotFound);
          }),
          _ =>
          {
            credentialCalls++;
            return Task.FromResult<GitHubPackagesCredential?>(null);
          }
        );

        CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, new FixedConfig(repoConfig), new PackableProjectService(testTerminal));

        await handler.Handle(new CheckVersionCommand { Package = "TimeWarp.Mediator", SourceVersion = "15.0.0-beta.3" }, CancellationToken.None);

        testTerminal.OutputContains("safe to release").ShouldBeTrue();
        handler.LastCheckVersionOutcome.ShouldBe(CheckVersionOutcome.NewVersion);
        Environment.ExitCode.ShouldBe(0);
        requests.ShouldAllBe(uri => uri.Host == "api.nuget.org");
        requests.Count.ShouldBe(1);
        credentialCalls.ShouldBe(0);
      }
      finally
      {
        Environment.ExitCode = originalExitCode;
      }
    }
  }

  public static async Task Unknown_feed_name_fails_before_any_request()
  {
    int originalExitCode = Environment.ExitCode;

    try
    {
      Environment.ExitCode = 0;

      int credentialCalls = 0;
      using TestTerminal testTerminal = new();
      StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
      using NuGetVersionService nuGetVersionService = new(stubHandler, _ =>
      {
        credentialCalls++;
        return Task.FromResult<GitHubPackagesCredential?>(null);
      });

      CheckVersionCommand.Handler handler = new(testTerminal, nuGetVersionService, new FixedConfig("nuget.org,myget"), new PackableProjectService(testTerminal));

      await handler.Handle(new CheckVersionCommand { Package = "TimeWarp.Nuru", SourceVersion = "1.0.0" }, CancellationToken.None);

      testTerminal.ErrorContains("checkVersionConfig.feeds").ShouldBeTrue();
      testTerminal.ErrorContains("'myget'").ShouldBeTrue();
      testTerminal.OutputContains("safe to release").ShouldBeFalse();
      handler.LastCheckVersionOutcome.ShouldBe(CheckVersionOutcome.InvalidInput);
      Environment.ExitCode.ShouldBe(1);
      stubHandler.RequestCount.ShouldBe(0);
      credentialCalls.ShouldBe(0);
    }
    finally
    {
      Environment.ExitCode = originalExitCode;
    }
  }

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
