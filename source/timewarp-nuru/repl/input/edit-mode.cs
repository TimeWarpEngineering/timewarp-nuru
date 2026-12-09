#region Purpose
// Enum of the REPL reader's editing modes, which decide how key presses are interpreted.
#endregion

#region Design
// - Normal is standard line editing; Search is interactive history search (Ctrl+R / Ctrl+S);
//   MenuComplete (menu-style completion selection) is reserved and not yet implemented.
#endregion

namespace TimeWarp.Nuru;

internal enum EditMode
{
  Normal,

  Search,

  MenuComplete
}
