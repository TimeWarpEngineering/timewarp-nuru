#region Purpose
// GitHub Packages half of NuGetVersionService: credential, base address discovery, requests and JSON reads.
#endregion

namespace DevCli;

internal sealed partial class NuGetVersionService
{
  private async Task<GitHubPackagesCredential> GetGitHubCredentialAsync(CancellationToken cancellationToken)
  {
    if (!GitHubCredentialResolved)
    {
      ResolvedGitHubPackagesCredential = await GitHubCredentialProvider(cancellationToken).ConfigureAwait(false);
      GitHubCredentialResolved = true;
    }

    return ResolvedGitHubPackagesCredential ?? throw new PackageFeedUnreadableException
    (
      $"no GitHub token: {GitHubPackagesCredential.GitHubTokenVariable} and {GitHubPackagesCredential.GhTokenVariable} are unset and '{GitHubPackagesCredential.GhAuthTokenSource}' returned none.",
      innerException: null,
      httpStatusCode: null
    );
  }

  private async Task<Uri> GetGitHubPackagesBaseAddressAsync(GitHubPackagesCredential gitHubPackagesCredential, CancellationToken cancellationToken)
  {
    if (GitHubPackagesBaseAddressUri is not null)
    {
      return GitHubPackagesBaseAddressUri;
    }

    if (GitHubPackagesIndexPackageFeedUnreadableException is not null)
    {
      throw GitHubPackagesIndexPackageFeedUnreadableException;
    }

    try
    {
      GitHubPackagesBaseAddressUri = await ReadGitHubPackagesBaseAddressAsync(gitHubPackagesCredential, cancellationToken).ConfigureAwait(false);
      return GitHubPackagesBaseAddressUri;
    }
    catch (PackageFeedUnreadableException packageFeedUnreadableException)
    {
      GitHubPackagesIndexPackageFeedUnreadableException = packageFeedUnreadableException;
      throw;
    }
  }

  private async Task<Uri> ReadGitHubPackagesBaseAddressAsync(GitHubPackagesCredential gitHubPackagesCredential, CancellationToken cancellationToken)
  {
    Uri indexUri = new(GitHubPackagesServiceIndexUrl);
    using HttpResponseMessage httpResponseMessage = await SendGitHubPackagesAsync(indexUri, gitHubPackagesCredential, cancellationToken).ConfigureAwait(false);

    if (!httpResponseMessage.IsSuccessStatusCode)
    {
      throw new PackageFeedUnreadableException
      (
        $"GitHub Packages answered HTTP {(int)httpResponseMessage.StatusCode} ({httpResponseMessage.StatusCode}) for its service index {indexUri} using the {gitHubPackagesCredential.Source} token.",
        innerException: null,
        httpResponseMessage.StatusCode
      );
    }

    NuGetServiceIndex? nuGetServiceIndex = await ReadGitHubPackagesJsonAsync(httpResponseMessage, indexUri, DevCliJsonContext.Default.NuGetServiceIndex, cancellationToken).ConfigureAwait(false);

    foreach (NuGetServiceIndexResource nuGetServiceIndexResource in nuGetServiceIndex?.Resources ?? [])
    {
      if (string.Equals(nuGetServiceIndexResource.Type, PackageBaseAddressResourceType, StringComparison.Ordinal) &&
          Uri.TryCreate(nuGetServiceIndexResource.Id, UriKind.Absolute, out Uri? baseAddressUri) &&
          baseAddressUri.Scheme == Uri.UriSchemeHttps)
      {
        return baseAddressUri;
      }
    }

    throw new PackageFeedUnreadableException($"GitHub Packages service index {indexUri} has no https {PackageBaseAddressResourceType} resource.", innerException: null, httpResponseMessage.StatusCode);
  }

  private async Task<HttpResponseMessage> SendGitHubPackagesAsync(Uri requestUri, GitHubPackagesCredential gitHubPackagesCredential, CancellationToken cancellationToken)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, requestUri);
    string basic = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"DevCli:{gitHubPackagesCredential.Token}"));
    httpRequestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", basic);

    try
    {
      return await HttpClient.SendAsync(httpRequestMessage, cancellationToken).ConfigureAwait(false);
    }
    catch (OperationCanceledException operationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      throw new PackageFeedUnreadableException($"GitHub Packages request timed out for {requestUri}.", operationCanceledException, System.Net.HttpStatusCode.RequestTimeout);
    }
    catch (HttpRequestException httpRequestException)
    {
      throw new PackageFeedUnreadableException($"GitHub Packages is unreachable at {requestUri}: {httpRequestException.Message}", httpRequestException, httpRequestException.StatusCode);
    }
  }

  private static async Task<T?> ReadGitHubPackagesJsonAsync<T>
  (
    HttpResponseMessage httpResponseMessage,
    Uri requestUri,
    System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> jsonTypeInfo,
    CancellationToken cancellationToken
  )
  {
    Stream stream = await httpResponseMessage.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
    await using (stream.ConfigureAwait(false))
    {
      try
      {
        return await System.Text.Json.JsonSerializer.DeserializeAsync(stream, jsonTypeInfo, cancellationToken).ConfigureAwait(false);
      }
      catch (System.Text.Json.JsonException jsonException)
      {
        throw new PackageFeedUnreadableException($"GitHub Packages returned HTTP {(int)httpResponseMessage.StatusCode} with a non-JSON body from {requestUri}: {jsonException.Message}", jsonException, httpResponseMessage.StatusCode);
      }
    }
  }
}
