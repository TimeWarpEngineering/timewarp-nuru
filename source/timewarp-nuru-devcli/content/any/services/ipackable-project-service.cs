#region Purpose
// Abstraction for deriving the set of packable projects (per MSBuild IsPackable)
// under a repo's source/ tree — replaces hand-maintained project/package-ID lists
// in pack, push, and check-version (kanban task 458-004).
#endregion

namespace DevCli;

internal sealed record PackableProject(string ProjectPath, string PackageId);

internal interface IPackableProjectService
{
  ValueTask<IReadOnlyList<PackableProject>> GetPackableProjectsAsync(string repoRoot, CancellationToken cancellationToken = default);
}
