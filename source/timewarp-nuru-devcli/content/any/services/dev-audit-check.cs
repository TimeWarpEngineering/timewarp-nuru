#region Purpose
// The extension point for `dev audit`: one repo-specific pre-test
// check, and the pass or fail result it returns.
#endregion
#region Design
// A repo implements IDevAuditCheck in its own tools/dev-cli and registers it in
// DevAuditChecks.AddRepoChecks (dev-audit-checks.cs). The shared AuditCommand owns the
// `audit` route, so a repo never defines it. Checks must be fast: `ganda repo audit`
// runs `dev audit` before every walk, merge and manual audit. No full test suite here.
// RunAsync takes a DevAuditContext (repo root, --force, --verbose) so a check reads the
// route's options without its own command.
#endregion

namespace DevCli;

internal interface IDevAuditCheck
{
  string Name { get; }

  ValueTask<DevAuditCheckResult> RunAsync(DevAuditContext devAuditContext, CancellationToken cancellationToken);
}

internal readonly record struct DevAuditCheckResult(bool Passed, string? Message)
{
  public static DevAuditCheckResult Pass(string? message = null) => new(true, message);

  public static DevAuditCheckResult Fail(string message) => new(false, message);
}
