#region Purpose
// What one `dev audit` run hands each check and the pass cache: the repo
// root and the route's --force and --verbose options.
#endregion
#region Design
// A record, not loose parameters, so a later option reaches every check without another
// IDevAuditCheck signature change. AuditCommand builds it from the route; an in-process
// caller (a repo's PR workflow running a named subset) builds its own.
#endregion

namespace DevCli;

internal sealed record DevAuditContext(string RepoRoot, bool Force = false, bool Verbose = false);
