#region Purpose
// One REPL key binding row: chord, function, description, and category.
#endregion

#region Design
// Key is the printed chord (for example Ctrl+a or LeftArrow); Function is the handler name (for
// example BeginningOfLine); Category is the function group (for example Cursor movement functions).
#endregion

namespace TimeWarp.Nuru;

public sealed record KeyBindingRow
(
  string Key,
  string Function,
  string Description,
  string Category
);
