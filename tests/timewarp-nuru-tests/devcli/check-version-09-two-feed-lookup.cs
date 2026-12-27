#!/usr/bin/env -S dotnet --

#region Purpose
// Pins the two-feed publish lookup (task 536) across nuget.org and the org GitHub Packages feed.
#endregion

#region Design
// - The fake handler answers with the shapes observed live: the real GitHub Packages service index, newest-first
//   version lists, NAME_UNKNOWN 404s, and 401 or 403 for missing access. No test touches the network or the machine's
//   tokens. The latest version is still the SemVer maximum even though GitHub Packages lists newest first.
// - On nuget.org-only repos GitHub Packages answers NAME_UNKNOWN, which means not found. With no usable token it
//   answers 401 for the service index; a token lacking read:packages gets 403 on the flat container.
// - One package only on GitHub Packages and one on neither is Partial, not None (the `dev release` resume step).
// - The routing handler defaults to nuget.org 404, the real GitHub Packages service index, and NAME_UNKNOWN 404 for
//   every id; flat-container URLs end in .../{id}/index.json.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text;
using global::DevCli;

[TestTag("DevCli")]
public class TwoFeedLookupTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<TwoFeedLookupTests>();

  public static async Task Found_on_nuget_org_only_is_published()
  {
    FeedStub feedStub = new() { NuGetOrg = _ => FeedStub.Versions("1.0.0", "1.1.0") };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.1.0").ShouldBe(PackagePublishVerdict.Published);
    packageFeedLookup.GitHubPackagesVersions.Count.ShouldBe(0);
    packageFeedLookup.GitHubPackageFeedUnreadableException.ShouldBeNull();
  }

  public static async Task Found_on_github_packages_only_is_published()
  {
    FeedStub feedStub = new() { GitHubPackages = _ => FeedStub.Versions("1.0.0-beta.16", "1.0.0-beta.15", "1.0.0-beta.9") };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0-beta.15").ShouldBe(PackagePublishVerdict.Published);
    packageFeedLookup.NuGetOrgVersions.Count.ShouldBe(0);
    packageFeedLookup.LatestVersion.ShouldBe("1.0.0-beta.16");
  }

  public static async Task Found_on_neither_is_not_published()
  {
    FeedStub feedStub = new()
    {
      NuGetOrg = _ => FeedStub.Versions("1.0.0"),
      GitHubPackages = _ => FeedStub.Versions("0.9.0")
    };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("2.0.0").ShouldBe(PackagePublishVerdict.NotPublished);
    packageFeedLookup.LatestVersion.ShouldBe("1.0.0");
  }

  public static async Task Github_packages_404_for_unknown_id_is_not_found()
  {
    FeedStub feedStub = new();
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.NotPublished);
    packageFeedLookup.GitHubPackageFeedUnreadableException.ShouldBeNull();
    packageFeedLookup.LatestVersion.ShouldBeNull();
  }

  public static async Task Github_packages_auth_failure_is_unknown()
  {
    FeedStub feedStub = new() { GitHubIndex = () => FeedStub.Unauthorized() };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    packageFeedLookup.GitHubPackageFeedUnreadableException.ShouldNotBeNull();
    packageFeedLookup.GitHubPackageFeedUnreadableException!.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    string refusal = string.Join("\n", packageFeedLookup.FormatUnknownRefusal("1.0.0"));
    refusal.ShouldContain("HTTP 401 Unauthorized");
    refusal.ShouldContain(NuGetVersionService.GitHubPackagesServiceIndexUrl);
    refusal.ShouldContain("gh auth refresh -h github.com -s read:packages");
    refusal.ShouldContain("packages: read");
    refusal.ShouldNotContain("already");
  }

  public static async Task Token_without_packages_access_is_unknown_not_published()
  {
    FeedStub feedStub = new() { GitHubPackages = _ => new HttpResponseMessage(HttpStatusCode.Forbidden) };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    packageFeedLookup.GitHubPackageFeedUnreadableException!.StatusDisplay.ShouldBe("HTTP 403 Forbidden");
    packageFeedLookup.GitHubPackageFeedUnreadableException.Message.ShouldContain("using the GITHUB_TOKEN token");
  }

  public static async Task No_token_is_unknown_without_a_request()
  {
    FeedStub feedStub = new();
    using NuGetVersionService nuGetVersionService = feedStub.CreateService(gitHubPackagesCredential: null);

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    packageFeedLookup.GitHubPackageFeedUnreadableException!.Message.ShouldContain("no GitHub token");
    packageFeedLookup.GitHubPackageFeedUnreadableException.StatusDisplay.ShouldBe("no HTTP response");
    feedStub.GitHubRequestCount.ShouldBe(0);
  }

  public static async Task Found_on_nuget_org_is_published_even_when_github_packages_fails()
  {
    FeedStub feedStub = new()
    {
      NuGetOrg = _ => FeedStub.Versions("1.0.0"),
      GitHubIndex = () => FeedStub.Unauthorized()
    };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Published);
    packageFeedLookup.Check("2.0.0").ShouldBe(PackagePublishVerdict.Unknown);
  }

  public static async Task Nuget_org_unreachable_throws()
  {
    FeedStub feedStub = new() { NuGetOrg = _ => throw new HttpRequestException("Name or service not known") };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None));

    httpRequestException.ShouldNotBeOfType<PackageFeedUnreadableException>();
  }

  public static async Task Nuget_org_outage_throws_with_status()
  {
    FeedStub feedStub = new() { NuGetOrg = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.LookupAsync("TimeWarp.Nuru", PackageFeeds.Both, CancellationToken.None));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
  }

  public static async Task Github_packages_unreachable_is_unknown()
  {
    FeedStub feedStub = new() { GitHubPackages = _ => throw new HttpRequestException("Connection refused") };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    packageFeedLookup.GitHubPackageFeedUnreadableException!.Message.ShouldContain("unreachable");
  }

  public static async Task Github_packages_5xx_and_malformed_answers_are_unknown()
  {
    Func<string, HttpResponseMessage>[] answers =
    [
      _ => new HttpResponseMessage(HttpStatusCode.InternalServerError),
      _ => FeedStub.Json("<html>Sign in</html>"),
      _ => FeedStub.Json("{\"versions\":[]}")
    ];

    foreach (Func<string, HttpResponseMessage> answer in answers)
    {
      FeedStub feedStub = new() { GitHubPackages = answer };
      using NuGetVersionService nuGetVersionService = feedStub.CreateService();

      PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

      packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    }
  }

  public static async Task Service_index_without_package_base_address_is_unknown()
  {
    FeedStub feedStub = new() { GitHubIndex = () => FeedStub.Json("{\"version\":\"3.0.0-beta.1\",\"resources\":[]}") };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);

    packageFeedLookup.Check("1.0.0").ShouldBe(PackagePublishVerdict.Unknown);
    packageFeedLookup.GitHubPackageFeedUnreadableException!.Message.ShouldContain(NuGetVersionService.PackageBaseAddressResourceType);
  }

  public static async Task Flat_container_url_comes_from_the_service_index_with_basic_auth()
  {
    FeedStub feedStub = new() { PackageBaseAddress = "https://feed.example.test/elsewhere/download" };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    await nuGetVersionService.LookupAsync("TimeWarp.Taratibu", PackageFeeds.Both, CancellationToken.None);
    await nuGetVersionService.LookupAsync("TimeWarp.Taratibu.Routines", PackageFeeds.Both, CancellationToken.None);

    feedStub.GitHubUris.ShouldBe(
    [
      NuGetVersionService.GitHubPackagesServiceIndexUrl,
      "https://feed.example.test/elsewhere/download/timewarp.taratibu/index.json",
      "https://feed.example.test/elsewhere/download/timewarp.taratibu.routines/index.json"
    ]);

    string expected = Convert.ToBase64String(Encoding.UTF8.GetBytes($"DevCli:{FeedStub.Token}"));
    feedStub.GitHubAuthorizations.ShouldAllBe(header => header == $"Basic {expected}");
    feedStub.NuGetOrgAuthorizations.ShouldAllBe(header => header == null);
  }

  public static async Task Release_gate_partial_state_counts_both_feeds()
  {
    FeedStub feedStub = new()
    {
      GitHubPackages = id => id == "timewarp.taratibu" ? FeedStub.Versions("1.0.0") : FeedStub.GitHubNotFound(id)
    };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();

    int published = 0;
    foreach (string pkg in new[] { "TimeWarp.Taratibu", "TimeWarp.Taratibu.Routines" })
    {
      PackageFeedLookup packageFeedLookup = await nuGetVersionService.LookupAsync(pkg, PackageFeeds.Both, CancellationToken.None);
      if (packageFeedLookup.Check("1.0.0") == PackagePublishVerdict.Published)
      {
        published++;
      }
    }

    PublishState publishState = PublishStateClassifier.Classify(2, published);
    publishState.ShouldBe(PublishState.Partial);
    ReleaseGuard.CheckPublishState(publishState, "1.0.0").Reason!.ShouldContain("partially published but was never tagged");
  }

  public static async Task Nuget_org_outage_aborts_the_release_with_the_lookup_reason()
  {
    FeedStub feedStub = new() { NuGetOrg = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();
    using TestTerminal testTerminal = new();
    CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
    CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(
      null, "1.0.0", "TimeWarp.Nuru", PackageFeedsResolver.Resolve("nuget.org"), CancellationToken.None);

    checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.LookupFailed);
    string reason = checkVersionResult.AbortReason!;
    reason.ShouldContain("nuget.org");
    reason.ShouldNotContain("already released");
    ReleasePipeline.CheckVersionGate(testTerminal, checkVersionResult, null).ShouldBe(reason);
    testTerminal.ErrorContains("Error: NuGet lookup").ShouldBeTrue();
    testTerminal.ErrorContains("Error: Error:").ShouldBeFalse();
  }

  public static async Task Abort_reason_names_the_feed_not_already_released()
  {
    FeedStub feedStub = new() { GitHubPackages = _ => new HttpResponseMessage(HttpStatusCode.Forbidden) };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();
    using TestTerminal testTerminal = new();
    CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
    CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(
      null, "1.0.0", "TimeWarp.Nuru", PackageFeedsResolver.Resolve("nuget.org,github-packages"), CancellationToken.None);

    checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.LookupFailed);
    string reason = checkVersionResult.AbortReason!;
    reason.ShouldContain(NuGetVersionService.GitHubPackagesServiceIndexUrl);
    reason.ShouldContain("HTTP 403 Forbidden");
    reason.ShouldContain("packages: read");
    reason.ShouldNotContain("already released");
  }

  public static async Task Highest_version_across_packages_overrides_partial_publish()
  {
    FeedStub feedStub = new()
    {
      GitHubPackages = id => id == "timewarp.taratibu" ? FeedStub.Versions("1.0.0") : FeedStub.Versions("2.0.0")
    };
    using NuGetVersionService nuGetVersionService = feedStub.CreateService();
    using TestTerminal testTerminal = new();
    CheckVersionService checkVersionService = new(nuGetVersionService, new PackableProjectService(testTerminal));
    PackageFeedsResolution packageFeedsResolution = PackageFeedsResolver.Resolve("github-packages");
    CheckVersionResult checkVersionResult = await checkVersionService.CheckAsync(null, "1.0.0", "TimeWarp.Taratibu,TimeWarp.Nuru", packageFeedsResolution, CancellationToken.None);
    checkVersionResult.CheckVersionOutcome.ShouldBe(CheckVersionOutcome.Behind);
    checkVersionResult.Latest.ShouldBe("2.0.0");
    (await checkVersionService.CheckAsync(null, "2.0.0", "TimeWarp.Taratibu,TimeWarp.Nuru", packageFeedsResolution, CancellationToken.None)).CheckVersionOutcome.ShouldBe(CheckVersionOutcome.PartiallyPublished);
    (await checkVersionService.CheckAsync(null, "3.0.0", "TimeWarp.Taratibu", packageFeedsResolution, CancellationToken.None)).CheckVersionOutcome.ShouldBe(CheckVersionOutcome.NewVersion);
    (await checkVersionService.CheckAsync(null, "3.0.0", ",", packageFeedsResolution, CancellationToken.None)).CheckVersionOutcome.ShouldBe(CheckVersionOutcome.NoPackages);
  }

  private sealed class FeedStub : HttpMessageHandler
  {
    public const string Token = "ghs_fake_token_for_tests";
    private const string GitHubHost = "nuget.pkg.github.com";

    public Func<string, HttpResponseMessage> NuGetOrg { get; init; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    public Func<string, HttpResponseMessage> GitHubPackages { get; init; } = GitHubNotFound;

    public Func<HttpResponseMessage>? GitHubIndex { get; init; }

    public string PackageBaseAddress { get; init; } = "https://nuget.pkg.github.com/TimeWarpEngineering/download";

    public List<string> GitHubUris { get; } = [];

    public List<string?> GitHubAuthorizations { get; } = [];

    public List<string?> NuGetOrgAuthorizations { get; } = [];

    public int GitHubRequestCount => GitHubUris.Count;

    public NuGetVersionService CreateService() =>
      new(this, _ => Task.FromResult<GitHubPackagesCredential?>(new GitHubPackagesCredential(Token, "GITHUB_TOKEN")));

    public NuGetVersionService CreateService(GitHubPackagesCredential? gitHubPackagesCredential) =>
      new(this, _ => Task.FromResult(gitHubPackagesCredential));

    public static HttpResponseMessage Versions(params string[] versions) =>
      Json($"{{\"versions\":[{string.Join(",", versions.Select(v => $"\"{v}\""))}]}}");

    public static HttpResponseMessage Json(string body) =>
      new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Unauthorized() =>
      new(HttpStatusCode.Unauthorized);

    public static HttpResponseMessage GitHubNotFound(string id) =>
      new(HttpStatusCode.NotFound)
      {
        Content = new StringContent($"{{\"errors\":[{{\"code\":\"NAME_UNKNOWN\",\"message\":\"Package with name '{id}' was not found in the package source 'TimeWarpEngineering'\"}}]}}", Encoding.UTF8, "application/json")
      };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      Uri uri = request.RequestUri!;
      string? authorization = request.Headers.Authorization?.ToString();

      if (uri.Host == "api.nuget.org")
      {
        NuGetOrgAuthorizations.Add(authorization);
        return Task.FromResult(NuGetOrg(IdFrom(uri)));
      }

      GitHubUris.Add(uri.ToString());
      GitHubAuthorizations.Add(authorization);

      if (uri.ToString() == NuGetVersionService.GitHubPackagesServiceIndexUrl)
      {
        return Task.FromResult(GitHubIndex?.Invoke() ?? Json(ServiceIndexBody()));
      }

      if (uri.Host == GitHubHost || uri.ToString().StartsWith(PackageBaseAddress, StringComparison.Ordinal))
      {
        return Task.FromResult(GitHubPackages(IdFrom(uri)));
      }

      throw new InvalidOperationException($"Unexpected request {uri}");
    }

    private static string IdFrom(Uri uri) => uri.Segments[^2].TrimEnd('/');

    private string ServiceIndexBody() =>
      $$"""
      {"version":"3.0.0-beta.1","resources":[
        {"@id":"{{PackageBaseAddress}}","@type":"PackageBaseAddress/3.0.0","comment":"Get package content (.nupkg)."},
        {"@id":"https://nuget.pkg.github.com/TimeWarpEngineering/query","@type":"SearchQueryService","comment":"Filter and search for packages by keyword."},
        {"@id":"https://nuget.pkg.github.com/TimeWarpEngineering","@type":"PackagePublish/2.0.0","comment":"Push and delete (or unlist) packages."},
        {"@id":"https://nuget.pkg.github.com/TimeWarpEngineering","@type":"RegistrationsBaseUrl","comment":"Get package metadata."}
      ]}
      """;
  }
}

}
