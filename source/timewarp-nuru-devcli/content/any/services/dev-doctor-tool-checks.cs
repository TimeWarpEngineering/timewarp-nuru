#region Purpose
// The `dev doctor` checks of area tools (kanban task 611): gh with a stored login, pwsh, and
// git with the checkout being a git work tree.
#endregion
#region Design
// Presence is a PATH lookup (DevDoctorPath.Find), so a missing tool is reported without
// starting a process. gh's login is `gh auth token`, which reads the stored credential locally;
// `gh auth status` is not used because it calls the GitHub API. The work tree check is
// `git rev-parse --is-inside-work-tree` in the repo root, also local.
//
// Installing a tool or logging in needs a human, so these remedies are NeedsHuman. Outside a
// git work tree there is no command to run from here, so that remedy is None.
#endregion

namespace DevCli;

/// <summary><c>gh</c> is on PATH and has a stored login.</summary>
internal sealed class GhDoctorCheck : IDevDoctorCheck
{
  public string Name => "gh";

  public string Area => DevDoctorChecks.ToolsArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string? gh = DevDoctorPath.Find("gh");
    if (gh is null)
    {
      return DevDoctorCheckResult.Fail("gh is not on PATH", "install the GitHub CLI: https://cli.github.com", DevDoctorFix.NeedsHuman);
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync(gh, ["auth", "token"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    return commandOutput is { ExitCode: 0 } && commandOutput.Stdout.Trim().Length > 0
      ? DevDoctorCheckResult.Pass($"{gh} has a stored login")
      : DevDoctorCheckResult.Fail("gh has no stored login", "gh auth login", DevDoctorFix.NeedsHuman);
  }
}

/// <summary><c>pwsh</c> is on PATH.</summary>
internal sealed class PwshDoctorCheck : IDevDoctorCheck
{
  public string Name => "pwsh";

  public string Area => DevDoctorChecks.ToolsArea;

  public ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    string? pwsh = DevDoctorPath.Find("pwsh");
    return ValueTask.FromResult
    (
      pwsh is not null
        ? DevDoctorCheckResult.Pass($"pwsh at {pwsh}")
        : DevDoctorCheckResult.Fail
          (
            "pwsh is not on PATH",
            "install PowerShell: https://learn.microsoft.com/powershell/scripting/install/installing-powershell",
            DevDoctorFix.NeedsHuman
          )
    );
  }
}

/// <summary><c>git</c> is on PATH and the checkout is a git work tree.</summary>
internal sealed class GitDoctorCheck : IDevDoctorCheck
{
  public string Name => "git";

  public string Area => DevDoctorChecks.ToolsArea;

  public async ValueTask<DevDoctorCheckResult> RunAsync(DevDoctorContext devDoctorContext, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(devDoctorContext);

    string? git = DevDoctorPath.Find("git");
    if (git is null)
    {
      return DevDoctorCheckResult.Fail("git is not on PATH", "install git: https://git-scm.com/downloads", DevDoctorFix.NeedsHuman);
    }

    CommandOutput? commandOutput = await DevDoctorPath
      .RunAsync(git, ["rev-parse", "--is-inside-work-tree"], devDoctorContext.RepoRoot, cancellationToken)
      .ConfigureAwait(false);
    return commandOutput is { ExitCode: 0 } && commandOutput.Stdout.Trim() == "true"
      ? DevDoctorCheckResult.Pass($"{devDoctorContext.RepoRoot} is a git work tree")
      : DevDoctorCheckResult.Fail($"{devDoctorContext.RepoRoot} is not a git work tree", "run dev doctor inside a git clone of this repo");
  }
}
