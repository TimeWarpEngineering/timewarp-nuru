#region Purpose
// Match workflow paths-ignore. The packages include readme.md and assets/logo.png, so both stay inputs.
#endregion

namespace DevCli;

internal static class NuruGreenKey
{
  internal static GreenKeyPaths GreenKeyPaths { get; } = new(
    ExcludedPrefixes: ["kanban/", "documentation/", ".agent/", ".claude/", "skills/", "assets/mascot/"],
    ExcludedFiles: ["changelog.md", "assets/timewarp-nuru-avatar.svg"]);
}
