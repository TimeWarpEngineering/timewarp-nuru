#region Purpose
// Finds the token NuGetVersionService sends to the org GitHub Packages feed
// (kanban task 536). The feed answers 401 to an anonymous request, even for a
// package id it does not have, so the publish gate needs a token to read it.
#endregion
#region Design
// Order: GITHUB_TOKEN, then GH_TOKEN, then `gh auth token`. Actions jobs pass
// the run token as GH_TOKEN; a local shell usually has only the gh login.
// Source names where the token came from, so a refusal can say which
// credential lacked read:packages without printing the token. A missing gh
// (NotFound), another launch failure, a failing `gh auth token` or blank output
// all mean "no token". The caller then refuses, it never treats the feed as empty.
#endregion

namespace DevCli;

internal sealed record GitHubPackagesCredential(string Token, string Source)
{
  public const string GitHubTokenVariable = "GITHUB_TOKEN";
  public const string GhTokenVariable = "GH_TOKEN";
  public const string GhAuthTokenSource = "gh auth token";

  public override string ToString() => $"GitHubPackagesCredential {{ Source = {Source} }}";

  public static async Task<GitHubPackagesCredential?> ResolveAsync(CancellationToken cancellationToken)
  {
    foreach (string variable in new[] { GitHubTokenVariable, GhTokenVariable })
    {
      string? value = Environment.GetEnvironmentVariable(variable);
      if (!string.IsNullOrWhiteSpace(value))
      {
        return new GitHubPackagesCredential(value.Trim(), variable);
      }
    }

    CommandOutput commandOutput;
    try
    {
      commandOutput = await Gh.Auth().Token()
        .WithNoValidation()
        .CaptureAsync(cancellationToken)
        .ConfigureAwait(false);
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }

    string token = commandOutput.Stdout.Trim();
    return commandOutput.ExitCode == 0 && token.Length > 0
      ? new GitHubPackagesCredential(token, GhAuthTokenSource)
      : null;
  }
}
