#!/usr/bin/env -S dotnet --

#region Purpose
// Exercise release orchestration without publishing or contacting GitHub.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.IO.Compression;
using System.Net.Sockets;
using System.Text;
using global::DevCli;

[TestTag("DevCli")]
public class ReleasePipelineTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ReleasePipelineTests>();

  public static async Task Missing_tools_report_launch_failures()
  {
    DirectoryInfo emptyDirectoryInfo = Directory.CreateTempSubdirectory("missing-tools-");
    string? originalPath = Environment.GetEnvironmentVariable("PATH");
    try
    {
      Environment.SetEnvironmentVariable("PATH", emptyDirectoryInfo.FullName);
      CommandOutput? doctorCommandOutput = await DevDoctorPath.RunAsync(
        "missing-doctor-tool-708", [], emptyDirectoryInfo.FullName, CancellationToken.None);
      doctorCommandOutput.ShouldBeNull();

      CommandOutput authCommandOutput = await Gh.Auth().Status().WithNoValidation().CaptureAsync(CancellationToken.None);
      GuardVerdict guardVerdict = ReleaseGuard.CheckAuthentication(authCommandOutput);
      guardVerdict.Ok.ShouldBeFalse();
      guardVerdict.Reason!.ShouldContain("install gh");

      ReleasePipeline.LocateRunOutcome locateRunOutcome = await ReleasePipeline.LocateCiRunForHeadAsync("abc123");
      locateRunOutcome.LocateRunStatus.ShouldBe(ReleasePipeline.LocateRunStatus.GhUnavailable);

      AttestationEvaluation attestationEvaluation = new(
        AttestationVerificationStatus.ReadyToVerify, new AttestationNoteDto(), [], [], "fixture", null);
      AttestationVerifyOutcome attestationVerifyOutcome = await AttestationVerifyRunner.VerifySignatureAsync(
        "abc123", attestationEvaluation, CancellationToken.None);
      attestationVerifyOutcome.AttestationVerificationStatus.ShouldBe(AttestationVerificationStatus.VerifierUnavailable);
    }
    finally
    {
      Environment.SetEnvironmentVariable("PATH", originalPath);
      emptyDirectoryInfo.Delete();
    }
  }

  public static async Task Wrong_tag_stops_before_version_lookup_or_notification()
  {
    string? originalEvent = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
    string? originalRef = Environment.GetEnvironmentVariable("GITHUB_REF_NAME");
    int originalExitCode = Environment.ExitCode;
    try
    {
      Environment.ExitCode = 0;
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", "release");
      Environment.SetEnvironmentVariable("GITHUB_REF_NAME", "invalid-tag");
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService,
        new RepoConfigService(testTerminal), new PackableProjectService(testTerminal),
        notifyAsync: (_, _) => throw new InvalidOperationException("Unexpected notification"));

      await releasePipeline.RunAsync(Directory.GetCurrentDirectory(), null, null);

      Environment.ExitCode.ShouldBe(1);
      testTerminal.OutputContains("release tag does not match source version").ShouldBeTrue();
      testTerminal.OutputContains("Step 2/6").ShouldBeFalse();
    }
    finally
    {
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", originalEvent);
      Environment.SetEnvironmentVariable("GITHUB_REF_NAME", originalRef);
      Environment.ExitCode = originalExitCode;
    }
  }

  public static Task Published_version_at_tag_reaches_CI_lookup() => ExerciseTagAsync(tagged: true);

  public static Task Published_version_without_tag_stops_at_version_check() => ExerciseTagAsync(tagged: false);

  private static async Task ExerciseTagAsync(bool tagged)
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("release-pin-");
    string originalDirectory = Directory.GetCurrentDirectory();
    string? originalEvent = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME");
    string? originalRepo = Environment.GetEnvironmentVariable("GH_REPO");
    int originalExitCode = Environment.ExitCode;
    try
    {
      Directory.SetCurrentDirectory(repoDirectoryInfo.FullName);
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", "workflow_dispatch");
      Environment.SetEnvironmentVariable("GH_REPO", null);
      Environment.ExitCode = 0;
      await Shell.Builder("git").WithArguments("init", "-b", "master").CaptureAsync(CancellationToken.None);
      await Shell.Builder("git").WithArguments("-c", "user.name=Test", "-c", "user.email=test@example.com",
        "commit", "--allow-empty", "--no-gpg-sign", "-m", "fixture").CaptureAsync(CancellationToken.None);
      if (tagged)
      {
        await Shell.Builder("git").WithArguments("tag", "v1.2.3").CaptureAsync(CancellationToken.None);
      }

      repoDirectoryInfo.CreateSubdirectory("source");
      await File.WriteAllTextAsync("source/Directory.Build.props", "<Project><PropertyGroup><Version>1.2.3</Version></PropertyGroup></Project>");
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new(new PublishedVersionHandler());
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService, new RepoConfigService(testTerminal), new FixtureProjects());

      await releasePipeline.RunAsync(repoDirectoryInfo.FullName, null, "off");

      testTerminal.OutputContains("Step 2/6").ShouldBeTrue();
      testTerminal.OutputContains("Step 3/6").ShouldBe(tagged);
      testTerminal.OutputContains("Version 1.2.3 was already released").ShouldBe(!tagged);
      Environment.ExitCode.ShouldBe(1);
    }
    finally
    {
      Directory.SetCurrentDirectory(originalDirectory);
      Environment.SetEnvironmentVariable("GITHUB_EVENT_NAME", originalEvent);
      Environment.SetEnvironmentVariable("GH_REPO", originalRepo);
      Environment.ExitCode = originalExitCode;
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  private sealed class FixtureProjects : IPackableProjectService
  {
    public ValueTask<IReadOnlyList<PackableProject>> GetPackableProjectsAsync(string repoRoot, CancellationToken cancellationToken = default)
      => ValueTask.FromResult<IReadOnlyList<PackableProject>>([new("First.csproj", "First")]);
  }

  private sealed class PublishedVersionHandler : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
      => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent("""{"versions":["1.2.3"]}""", Encoding.UTF8, "application/json")
      });
  }

  private static async Task WritePackageAsync(string path, string packageId, string version)
  {
    using ZipArchive zipArchive = ZipFile.Open(path, ZipArchiveMode.Create);
    using StreamWriter streamWriter = new(zipArchive.CreateEntry($"{packageId}.nuspec").Open());
    await streamWriter.WriteAsync($"<package><metadata><id>{packageId}</id><version>{version}</version><authors>Test</authors><description>Fixture</description></metadata></package>");
  }

  private static readonly string[] ExpectedUploads = ["/package", "/symbols"];

  public static Task Duplicate_package_still_uploads_symbols() => ExerciseSymbolsAsync(HttpStatusCode.Conflict, HttpStatusCode.Created);

  public static Task First_publish_uploads_symbols_once() => ExerciseSymbolsAsync(HttpStatusCode.Created, HttpStatusCode.Created);

  public static Task Rejected_symbols_prevent_notification() => ExerciseSymbolsAsync(HttpStatusCode.Conflict, HttpStatusCode.BadRequest);

  private static async Task ExerciseSymbolsAsync(HttpStatusCode packageHttpStatusCode, HttpStatusCode symbolHttpStatusCode)
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("release-symbols-");
    using TcpListener probeTcpListener = new(IPAddress.Loopback, 0);
    probeTcpListener.Start();
    string prefix = $"http://127.0.0.1:{((IPEndPoint)probeTcpListener.LocalEndpoint).Port}/";
    probeTcpListener.Stop();
    using HttpListener httpListener = new();
    httpListener.Prefixes.Add(prefix);
    httpListener.Start();
    List<string> uploads = [];
    Task server = ServeAsync();
    try
    {
      string feed = prefix + "index.json";
      await File.WriteAllTextAsync(Path.Combine(repoDirectoryInfo.FullName, "NuGet.Config"),
        $"""<configuration><packageSources><clear/><add key="fixture" value="{feed}" allowInsecureConnections="true"/></packageSources></configuration>""");
      string packages = repoDirectoryInfo.CreateSubdirectory("artifacts/packages").FullName;
      await WritePackageAsync(Path.Combine(packages, "First.1.2.3.nupkg"), "First", "1.2.3");
      await WritePackageAsync(Path.Combine(packages, "First.1.2.3.snupkg"), "First", "1.2.3");
      int notifications = 0;
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService,
        new RepoConfigService(testTerminal), new FixtureProjects(), feed, (_, _) =>
        {
          notifications++;
          return Task.CompletedTask;
        });

      Task PushAsync() => releasePipeline.PushAndNotifyAsync(repoDirectoryInfo.FullName, [new("First.csproj", "First")], "1.2.3", "fixture");
      if (symbolHttpStatusCode == HttpStatusCode.BadRequest)
      {
        InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(PushAsync);
        invalidOperationException.Message.ShouldContain("First.1.2.3.snupkg");
        notifications.ShouldBe(0);
      }
      else
      {
        await PushAsync();
        notifications.ShouldBe(1);
      }

      uploads.ShouldBe(ExpectedUploads);
    }
    finally
    {
      httpListener.Close();
      await server;
      repoDirectoryInfo.Delete(recursive: true);
    }

    async Task ServeAsync()
    {
      while (httpListener.IsListening)
      {
        HttpListenerContext httpListenerContext;
        try
        {
          httpListenerContext = await httpListener.GetContextAsync();
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
          return;
        }

        string path = httpListenerContext.Request.Url!.AbsolutePath.TrimEnd('/');
        using HttpListenerResponse httpListenerResponse = httpListenerContext.Response;
        if (path == "/index.json")
        {
          httpListenerResponse.ContentType = "application/json";
          await httpListenerResponse.OutputStream.WriteAsync(Encoding.UTF8.GetBytes($$"""
            {"version":"3.0.0","resources":[
              {"@id":"{{prefix}}package","@type":"PackagePublish/2.0.0"},
              {"@id":"{{prefix}}symbols","@type":"SymbolPackagePublish/4.9.0"}]}
            """));
        }
        else
        {
          await httpListenerContext.Request.InputStream.CopyToAsync(Stream.Null);
          uploads.Add(path);
          httpListenerResponse.StatusCode = (int)(path == "/package" ? packageHttpStatusCode : symbolHttpStatusCode);
        }
      }
    }
  }

  public static Task Notify_once_after_both_packages_reach_the_feed() =>
    ExercisePushAsync(failSecondPush: false);

  public static Task Failed_second_push_skips_notification() =>
    ExercisePushAsync(failSecondPush: true);

  private static async Task ExercisePushAsync(bool failSecondPush)
  {
    DirectoryInfo repoDirectoryInfo = Directory.CreateTempSubdirectory("release-push-");
    try
    {
      string feed = repoDirectoryInfo.CreateSubdirectory("feed").FullName;
      string packages = repoDirectoryInfo.CreateSubdirectory("artifacts/packages").FullName;
      PackableProject[] projects = [new("First.csproj", "First"), new("Second.csproj", "Second")];
      const string Version = "1.2.3";
      foreach (PackableProject packableProject in projects)
      {
        string path = Path.Combine(packages, $"{packableProject.PackageId}.{Version}.nupkg");
        if (failSecondPush && packableProject.PackageId == "Second")
        {
          await File.WriteAllTextAsync(path, "invalid archive");
          continue;
        }

        await WritePackageAsync(path, packableProject.PackageId, Version);
      }

      int notifications = 0;
      using TestTerminal testTerminal = new();
      using NuGetVersionService nuGetVersionService = new();
      ReleasePipeline releasePipeline = new(testTerminal, nuGetVersionService,
        new RepoConfigService(testTerminal), new PackableProjectService(testTerminal),
        feed, (published, version) =>
        {
          notifications++;
          published.ShouldBe(projects);
          version.ShouldBe(Version);
          foreach (PackableProject packableProject in projects)
          {
            File.Exists(Path.Combine(feed, $"{packableProject.PackageId}.{Version}.nupkg")).ShouldBeTrue();
          }

          return Task.CompletedTask;
        });

      if (failSecondPush)
      {
        InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(() =>
          releasePipeline.PushAndNotifyAsync(repoDirectoryInfo.FullName, projects, Version, null));
        invalidOperationException.Message.ShouldContain("Failed to push Second");
        File.Exists(Path.Combine(feed, $"First.{Version}.nupkg")).ShouldBeTrue();
        notifications.ShouldBe(0);
      }
      else
      {
        await releasePipeline.PushAndNotifyAsync(repoDirectoryInfo.FullName, projects, Version, null);
        notifications.ShouldBe(1);
      }
    }
    finally
    {
      repoDirectoryInfo.Delete(recursive: true);
    }
  }

  public static async Task Typed_runs_keep_only_matching_non_PR_candidates_and_prefer_push()
  {
    IReadOnlyList<CiRunSummary> candidates = CiRunLookup.Candidates(
      [
        new() { DatabaseId = 1, HeadSha = "abc", Event = "workflow_dispatch" },
        new() { DatabaseId = 2, HeadSha = "abc", Event = "pull_request" },
        new() { DatabaseId = 3, HeadSha = "other", Event = "push" },
        new() { DatabaseId = 4, HeadSha = "abc", Event = "push" }
      ], "abc");

    candidates.Count.ShouldBe(2);
    candidates[0].DatabaseId.ShouldBe(4L);
    candidates[1].DatabaseId.ShouldBe(1L);
    await Task.CompletedTask;
  }
}
}
#endif
