#region Purpose
// Syntax node for the end-of-options separator (--) in a route pattern.
#endregion

#region Design
// Everything after the separator is positional, not an option; this is the POSIX convention. For
// git checkout -- {file}, the separator stops the file being read as an option or branch name.
#endregion

namespace TimeWarp.Nuru;

internal record EndOfOptionsSyntax() : SegmentSyntax
{
  public override string ToString() => "EndOfOptions: '--'";
}
