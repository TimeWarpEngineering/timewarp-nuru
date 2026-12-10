#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that NuGetVersionService fails closed: only HTTP 404 means not published, and invalid package ids
// are rejected before any HTTP call (task 470-007).
#endregion

#region Design
// - Only HTTP 404 maps to not published; every other non-success status throws HttpRequestException carrying the
//   status code, and an invalid package id is rejected before any HTTP call.
// - NuGetVersionIndex.Versions defaults to [], so an empty JSON object "{}" must not read as never published.
// - A captive-portal or proxy HTML page must surface as HttpRequestException so the callers' fail-closed catch sees it,
//   not escape as JsonException.
// - HttpClient reports its own timeout as TaskCanceledException while the caller's token is untouched; that must become
//   HttpRequestException.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.Text;
using System.Text.Json;
using global::DevCli;

[TestTag("DevCli")]
public class FailClosedLookupTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<FailClosedLookupTests>();

  public static async Task Not_found_yields_empty_list()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    IReadOnlyList<string> versions = await nuGetVersionService
      .GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None)
      .ConfigureAwait(false);

    versions.Count.ShouldBe(0);
  }

  public static async Task Service_unavailable_throws_with_status()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
  }

  public static async Task Too_many_requests_throws()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
  }

  public static async Task Unauthorized_throws()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Success_returns_versions()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{\"versions\":[\"1.0.0\",\"1.1.0\"]}", Encoding.UTF8, "application/json")
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    IReadOnlyList<string> versions = await nuGetVersionService
      .GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None)
      .ConfigureAwait(false);

    versions.ShouldBe(["1.0.0", "1.1.0"]);
  }

  public static async Task Null_body_on_success_throws()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("null", Encoding.UTF8, "application/json")
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));
  }

  public static async Task Empty_object_body_on_success_throws()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{}", Encoding.UTF8, "application/json")
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task Empty_versions_array_on_success_throws()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("{\"versions\":[]}", Encoding.UTF8, "application/json")
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));
  }

  public static async Task Non_json_body_on_success_throws_http_request_exception()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
      Content = new StringContent("<html><body>Sign in</body></html>", Encoding.UTF8, "text/html")
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.OK);
    httpRequestException.InnerException.ShouldBeOfType<JsonException>();
  }

  public static async Task Client_timeout_throws_http_request_exception()
  {
    StubHandler stubHandler = new(_ => throw new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    HttpRequestException httpRequestException = await Should.ThrowAsync<HttpRequestException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false));

    httpRequestException.StatusCode.ShouldBe(HttpStatusCode.RequestTimeout);
    httpRequestException.InnerException.ShouldBeOfType<TaskCanceledException>();
  }

  public static async Task Caller_cancellation_propagates()
  {
    using CancellationTokenSource cancellationTokenSource = new();
    StubHandler stubHandler = new(_ =>
    {
      cancellationTokenSource.Cancel();
      throw new OperationCanceledException(cancellationTokenSource.Token);
    });
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    await Should.ThrowAsync<OperationCanceledException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", cancellationTokenSource.Token).ConfigureAwait(false));
  }

  public static async Task Invalid_id_throws_before_request()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    await Should.ThrowAsync<ArgumentException>(async () =>
      await nuGetVersionService.GetPackageVersionsAsync("../evil", CancellationToken.None).ConfigureAwait(false));

    stubHandler.RequestCount.ShouldBe(0);
  }

  public static async Task Request_url_is_lowercased_flat_container_index()
  {
    StubHandler stubHandler = new(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
    using NuGetVersionService nuGetVersionService = new(stubHandler);

    await nuGetVersionService.GetPackageVersionsAsync("TimeWarp.Nuru", CancellationToken.None).ConfigureAwait(false);

    stubHandler.LastRequestUri.ShouldNotBeNull();
    stubHandler.LastRequestUri!.ToString().ShouldBe("https://api.nuget.org/v3-flatcontainer/timewarp.nuru/index.json");
  }

  public static async Task IsValidPackageId_accepts_valid_ids()
  {
    string maxLengthId = new('a', NuGetVersionService.MaxPackageIdLength);
    string[] validIds =
    [
      "TimeWarp.Nuru",
      "a",
      "a-b_c.d1",
      maxLengthId
    ];

    foreach (string id in validIds)
    {
      NuGetVersionService.IsValidPackageId(id).ShouldBeTrue(id);
    }

    await Task.CompletedTask;
  }

  public static async Task IsValidPackageId_rejects_invalid_ids()
  {
    string tooLongId = new('a', NuGetVersionService.MaxPackageIdLength + 1);
    string?[] invalidIds =
    [
      null,
      "",
      ".a",
      "a.",
      "a..b",
      "a/b",
      "../evil",
      "a b",
      "ü",
      tooLongId
    ];

    foreach (string? id in invalidIds)
    {
      NuGetVersionService.IsValidPackageId(id).ShouldBeFalse(id ?? "<null>");
    }

    await Task.CompletedTask;
  }

  private sealed class StubHandler : HttpMessageHandler
  {
    private readonly Func<HttpRequestMessage, HttpResponseMessage> Factory;

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory)
    {
      Factory = factory;
    }

    public int RequestCount { get; private set; }

    public Uri? LastRequestUri { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      RequestCount++;
      LastRequestUri = request.RequestUri;
      return Task.FromResult(Factory(request));
    }
  }
}

}
