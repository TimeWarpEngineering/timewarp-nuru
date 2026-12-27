#region Purpose
// Whether a GitHub Actions event may look up or write a green marker, and the pull request fields the ledger reads.
#endregion

#region Design
// A candidate is a master push or a same-repo pull request. A fork pull request may look up and must not write.
// release, schedule, and workflow_dispatch never look up and never write, so a manual dispatch is always a full run.
// A pull_request run checks out the synthetic merge commit. The head commit, which carries the force trailer,
// is pull_request.head.sha.
#endregion

namespace DevCli;

internal static class GreenKeyEvent
{
  internal static GreenKeyDisposition Classify(
    string? eventName,
    string? githubRef,
    string? repository,
    string? headRepositoryFullName,
    bool releaseMode,
    out string reason)
  {
    if (releaseMode || string.Equals(eventName, "release", StringComparison.Ordinal))
    {
      reason = "release";
      return GreenKeyDisposition.Excluded;
    }

    if (string.Equals(eventName, "schedule", StringComparison.Ordinal))
    {
      reason = "schedule";
      return GreenKeyDisposition.Excluded;
    }

    if (string.Equals(eventName, "workflow_dispatch", StringComparison.Ordinal))
    {
      reason = "workflow_dispatch";
      return GreenKeyDisposition.Excluded;
    }

    if (string.Equals(eventName, "push", StringComparison.Ordinal))
    {
      if (string.Equals(githubRef, "refs/heads/master", StringComparison.Ordinal))
      {
        reason = "master-push";
        return GreenKeyDisposition.Candidate;
      }

      reason = "non-master-push";
      return GreenKeyDisposition.Excluded;
    }

    if (string.Equals(eventName, "pull_request", StringComparison.Ordinal))
    {
      if (string.IsNullOrEmpty(repository) || string.IsNullOrEmpty(headRepositoryFullName))
      {
        reason = "pull-request-repo-unknown";
        return GreenKeyDisposition.Fork;
      }

      if (string.Equals(headRepositoryFullName, repository, StringComparison.Ordinal))
      {
        reason = "same-repo-pull-request";
        return GreenKeyDisposition.Candidate;
      }

      reason = "fork-pull-request";
      return GreenKeyDisposition.Fork;
    }

    reason = "not-a-candidate-event";
    return GreenKeyDisposition.Excluded;
  }

  internal static string? TryReadHeadRepository(string? json) => ReadHead(json, "repo");

  internal static string? TryReadPullRequestHeadSha(string? json) => ReadHead(json, "sha");

  private static string? ReadHead(string? json, string property)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return null;
    }

    try
    {
      using System.Text.Json.JsonDocument jsonDocument = System.Text.Json.JsonDocument.Parse(json);
      if (!TryGetPullRequestHead(jsonDocument.RootElement, out System.Text.Json.JsonElement head))
      {
        return null;
      }

      if (property == "repo")
      {
        if (!head.TryGetProperty("repo", out System.Text.Json.JsonElement repo) || repo.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
          return null;
        }

        return JsonText(repo, "full_name");
      }

      return JsonText(head, property);
    }
    catch (System.Text.Json.JsonException)
    {
      return null;
    }
  }

  private static bool TryGetPullRequestHead(System.Text.Json.JsonElement root, out System.Text.Json.JsonElement head)
  {
    head = default;
    return root.ValueKind == System.Text.Json.JsonValueKind.Object
      && root.TryGetProperty("pull_request", out System.Text.Json.JsonElement pullRequest)
      && pullRequest.ValueKind == System.Text.Json.JsonValueKind.Object
      && pullRequest.TryGetProperty("head", out head)
      && head.ValueKind == System.Text.Json.JsonValueKind.Object;
  }

  internal static string? JsonText(System.Text.Json.JsonElement element, string name) =>
    element.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String
      ? value.GetString()
      : null;
}

internal enum GreenKeyDisposition
{
  Candidate,

  Fork,

  Excluded
}
