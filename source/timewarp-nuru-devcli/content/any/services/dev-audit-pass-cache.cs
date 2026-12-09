#region Purpose
// The optional pass-cache hook for `dev audit`: skip every check when
// these inputs already passed, and record a pass only when every check passed.
#endregion
#region Design
// DevAuditRunner asks for a key first. A null key means "these inputs cannot be named"
// (a dirty worktree, no git): the run goes ahead and records nothing. With a key and no
// --force, a recorded pass for that key skips the run. The runner records the key only
// after every check passed, so a failed run is never read back as a pass.
// A repo opts in through DevAuditChecks.ConfigurePassCache; DevAuditTreeStamp is the
// ready-made implementation. The in-process subset run (DevAuditChecks.Named) passes no
// cache, so it neither skips nor records.
#endregion

namespace DevCli;

internal interface IDevAuditPassCache
{
  ValueTask<string?> KeyAsync(DevAuditContext devAuditContext, CancellationToken cancellationToken);

  bool HasPass(DevAuditContext devAuditContext, string key);

  void RecordPass(DevAuditContext devAuditContext, string key);
}
