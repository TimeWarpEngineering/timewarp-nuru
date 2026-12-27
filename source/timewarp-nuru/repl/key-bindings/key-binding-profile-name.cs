#region Purpose
// Select a built-in editing profile through ReplOptions.
#endregion

#region Design
// Default allows JSON discovery. The names also identify profiles in JSON and the REPL.
#endregion

namespace TimeWarp.Nuru;

public enum KeyBindingProfileName
{
  Default,
  Emacs,
  Vi,
  VSCode
}
