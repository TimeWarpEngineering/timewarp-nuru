#region Purpose
// What one `dev doctor` run hands each check (kanban task 611): the checkout's root.
#endregion
#region Design
// A record, like DevAuditContext, so a later input reaches every check without changing the
// IDevDoctorCheck signature. DoctorCommand builds it from the git root, or the current
// directory outside a git work tree so the `git` check can report that instead of crashing.
#endregion

namespace DevCli;

/// <summary>
/// The inputs of one <c>dev doctor</c> run, passed to every <see cref="IDevDoctorCheck"/>.
/// </summary>
/// <param name="RepoRoot">The checkout root the checks read.</param>
internal sealed record DevDoctorContext(string RepoRoot);
