#region Purpose
// Compile the documented green-key configuration and observe call without contacting GitHub.
#endregion

namespace DevCli;

internal static class GreenKeyWorkflow
{
  internal static Task<GreenKeyObservation> ObserveAsync(
    ITerminal terminal,
    bool releaseMode,
    CancellationToken cancellationToken)
  {
    GreenKeyPaths greenKeyPaths = new(ExcludedPrefixes: ["notes/"], ExcludedFiles: ["changes.md"]);
    return GreenKeyLedger.ObserveAsync(terminal, greenKeyPaths, releaseMode, cancellationToken);
  }
}
