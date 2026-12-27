#region Purpose
// Binds and formats REPL key bindings the way Get-PSReadLineKeyHandler does.
#endregion

#region Design
// Built-in profiles bind the assignments through the registry. For the active profile, use
// the final reader dictionary so removals, overrides and additions also work for third-party
// profiles. Delegate equality identifies registered actions without invoking custom handlers.
// Letters render lowercase (Ctrl+a). Named keys keep their ConsoleKey name (LeftArrow).
// Punctuation renders as the character (Alt+., Alt+<, Ctrl+-).
// List throws ArgumentException without a ParamName: ArgumentException appends the name to Message,
// and this text is shown to users. Profile names are matched case-sensitively; the key filter
// matches a parseable chord exactly, otherwise as a case-insensitive substring of the printed chord.
#endregion

namespace TimeWarp.Nuru;

public static partial class KeyBindingCatalog
{
  private const string BasicEditing = "Basic editing functions";
  private const string CursorMovement = "Cursor movement functions";
  private const string History = "History functions";
  private const string Completion = "Completion functions";
  private const string Selection = "Selection functions";
  private const string Miscellaneous = "Miscellaneous functions";

  private static readonly string[] CategoryOrder =
  [
    BasicEditing,
    CursorMovement,
    History,
    Completion,
    Selection,
    Miscellaneous
  ];

  private static readonly Dictionary<ConsoleKey, (string Plain, string Shifted)> OemGlyphs = new()
  {
    [ConsoleKey.OemPeriod] = (".", ">"),
    [ConsoleKey.OemComma] = (",", "<"),
    [ConsoleKey.OemMinus] = ("-", "_"),
    [ConsoleKey.OemPlus] = ("=", "+"),
    [ConsoleKey.Oem1] = (";", ":"),
    [ConsoleKey.Oem2] = ("/", "?"),
    [ConsoleKey.Oem3] = ("`", "~"),
    [ConsoleKey.Oem4] = ("[", "{"),
    [ConsoleKey.Oem5] = ("\\", "|"),
    [ConsoleKey.Oem6] = ("]", "}"),
    [ConsoleKey.Oem7] = ("'", "\"")
  };

  private static readonly Dictionary<ConsoleKey, string> ShiftedDigits = new()
  {
    [ConsoleKey.D1] = "!",
    [ConsoleKey.D2] = "@",
    [ConsoleKey.D3] = "#",
    [ConsoleKey.D4] = "$",
    [ConsoleKey.D5] = "%",
    [ConsoleKey.D6] = "^",
    [ConsoleKey.D7] = "&",
    [ConsoleKey.D8] = "*",
    [ConsoleKey.D9] = "(",
    [ConsoleKey.D0] = ")"
  };

  public static IReadOnlyList<string> ProfileNames { get; } = Enum.GetNames<KeyBindingProfileName>();

  public static bool IsKnownProfile(string profileName) =>
    !string.IsNullOrWhiteSpace(profileName)
    && ProfileNames.Contains(profileName, StringComparer.Ordinal);

  public static string FormatChord(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers)
  {
    string keyText = FormatKey(consoleKey, ref consoleModifiers);
    List<string> parts = [];
    if ((consoleModifiers & ConsoleModifiers.Control) != 0)
    {
      parts.Add("Ctrl");
    }

    if ((consoleModifiers & ConsoleModifiers.Alt) != 0)
    {
      parts.Add("Alt");
    }

    if ((consoleModifiers & ConsoleModifiers.Shift) != 0)
    {
      parts.Add("Shift");
    }

    parts.Add(keyText);
    return string.Join('+', parts);
  }

  internal static Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> Bind
  (
    string profileName,
    ReplConsoleReader replConsoleReader
  )
  {
    ArgumentNullException.ThrowIfNull(replConsoleReader);
    EnsureTable();
    Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings = [];
    foreach (Assignment assignment in Assignments)
    {
      if (assignment.Profile == profileName)
      {
        bindings.Add
        (
          (assignment.ConsoleKey, assignment.ConsoleModifiers),
          KeyBindingActionRegistry.GetAction(assignment.Function, replConsoleReader)
        );
      }
    }

    return bindings;
  }

  internal static string RenderActive
  (
    ReplConsoleReader replConsoleReader,
    string? key,
    string? function,
    bool detailed
  )
  {
    EnsureTable();
    Dictionary<Func<Task>, string> names = [];
    foreach (string name in KeyBindingActionRegistry.GetAvailableActions())
    {
      names.Add(KeyBindingActionRegistry.GetAction(name, replConsoleReader), name);
    }

    string profileName = replConsoleReader.ProfileName;
    List<Assignment> active = [];
    foreach (((ConsoleKey consoleKey, ConsoleModifiers consoleModifiers), Func<Task> handler) in replConsoleReader.ActiveBindings)
    {
      active.Add(new Assignment(profileName, consoleKey, consoleModifiers, names.GetValueOrDefault(handler, "Custom")));
    }

    return Format(profileName, Filter(active, key, function), detailed);
  }

  public static IReadOnlyList<KeyBindingRow> List
  (
    string profileName,
    string? key = null,
    string? function = null
  )
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(profileName);
    EnsureTable();

    if (!IsKnownProfile(profileName))
    {
      throw new ArgumentException
      (
        $"Unknown key binding profile: '{profileName}'. Valid profiles are: {string.Join(", ", ProfileNames)}."
      );
    }

    return Filter(Assignments.Where(assignment => assignment.Profile == profileName), key, function);
  }

  private static List<KeyBindingRow> Filter(IEnumerable<Assignment> assignments, string? key, string? function)
  {
    string? keyFilter = string.IsNullOrWhiteSpace(key) ? null : key.Trim();
    string? functionFilter = string.IsNullOrWhiteSpace(function) ? null : function.Trim();
    bool keyIsExact = false;
    (ConsoleKey Key, ConsoleModifiers Modifiers) chord = default;
    if (keyFilter is not null)
    {
      try
      {
        chord = KeyBindingComboParser.Parse(keyFilter);
        keyIsExact = true;
      }
      catch (KeyBindingConfigException)
      {
        keyIsExact = false;
      }
    }

    List<KeyBindingRow> rows = [];
    foreach (Assignment assignment in assignments)
    {
      string display = FormatChord(assignment.ConsoleKey, assignment.ConsoleModifiers);
      if (keyFilter is not null)
      {
        bool matchesKey = keyIsExact
          ? assignment.ConsoleKey == chord.Key && assignment.ConsoleModifiers == chord.Modifiers
          : display.Contains(keyFilter, StringComparison.OrdinalIgnoreCase);
        if (!matchesKey)
        {
          continue;
        }
      }

      if (functionFilter is not null
        && !assignment.Function.Contains(functionFilter, StringComparison.OrdinalIgnoreCase))
      {
        continue;
      }

      FunctionInfo functionInfo = Functions[assignment.Function];
      rows.Add(new KeyBindingRow(display, assignment.Function, functionInfo.Description, functionInfo.Category));
    }

    return rows;
  }

  public static string Render
  (
    string profileName,
    string? key = null,
    string? function = null,
    bool detailed = false
  )
  {
    IReadOnlyList<KeyBindingRow> rows = List(profileName, key, function);
    return Format(profileName, rows, detailed);
  }

  public static string Format(string profileName, IReadOnlyList<KeyBindingRow> rows, bool detailed)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(profileName);
    ArgumentNullException.ThrowIfNull(rows);

    StringBuilder stringBuilder = new();
    stringBuilder.Append("Profile: ");
    stringBuilder.AppendLine(profileName);

    if (rows.Count == 0)
    {
      stringBuilder.AppendLine();
      stringBuilder.AppendLine("No key bindings match.");
      return stringBuilder.ToString().TrimEnd();
    }

    bool firstCategory = true;
    foreach (string category in CategoryOrder)
    {
      List<KeyBindingRow> group = [];
      foreach (KeyBindingRow keyBindingRow in rows)
      {
        if (keyBindingRow.Category == category)
        {
          group.Add(keyBindingRow);
        }
      }

      if (group.Count == 0)
      {
        continue;
      }

      stringBuilder.AppendLine();
      if (!firstCategory)
      {
        stringBuilder.AppendLine();
      }

      firstCategory = false;
      stringBuilder.AppendLine(category);
      stringBuilder.AppendLine(new string('=', category.Length));

      if (detailed)
      {
        AppendDetailed(stringBuilder, group);
      }
      else
      {
        AppendTable(stringBuilder, group);
      }
    }

    return stringBuilder.ToString().TrimEnd();
  }

  private static void AppendTable(StringBuilder stringBuilder, List<KeyBindingRow> group)
  {
    int keyWidth = "Key".Length;
    int functionWidth = "Function".Length;
    foreach (KeyBindingRow keyBindingRow in group)
    {
      if (keyBindingRow.Key.Length > keyWidth)
      {
        keyWidth = keyBindingRow.Key.Length;
      }

      if (keyBindingRow.Function.Length > functionWidth)
      {
        functionWidth = keyBindingRow.Function.Length;
      }
    }

    stringBuilder.Append("Key".PadRight(keyWidth));
    stringBuilder.Append("  ");
    stringBuilder.Append("Function".PadRight(functionWidth));
    stringBuilder.Append("  ");
    stringBuilder.AppendLine("Description");

    stringBuilder.Append('-', keyWidth);
    stringBuilder.Append("  ");
    stringBuilder.Append('-', functionWidth);
    stringBuilder.Append("  ");
    stringBuilder.AppendLine(new string('-', "Description".Length));

    foreach (KeyBindingRow groupedKeyBindingRow in group)
    {
      stringBuilder.Append(groupedKeyBindingRow.Key.PadRight(keyWidth));
      stringBuilder.Append("  ");
      stringBuilder.Append(groupedKeyBindingRow.Function.PadRight(functionWidth));
      stringBuilder.Append("  ");
      stringBuilder.AppendLine(groupedKeyBindingRow.Description);
    }
  }

  private static void AppendDetailed(StringBuilder stringBuilder, List<KeyBindingRow> group)
  {
    for (int index = 0; index < group.Count; index++)
    {
      KeyBindingRow keyBindingRow = group[index];
      if (index > 0)
      {
        stringBuilder.AppendLine();
      }

      stringBuilder.AppendLine(keyBindingRow.Key);
      stringBuilder.Append("  Function: ");
      stringBuilder.AppendLine(keyBindingRow.Function);
      stringBuilder.Append("  Category: ");
      stringBuilder.AppendLine(keyBindingRow.Category);
      stringBuilder.Append("  Description: ");
      stringBuilder.AppendLine(keyBindingRow.Description);
    }
  }

  private static string FormatKey(ConsoleKey consoleKey, ref ConsoleModifiers consoleModifiers)
  {
    if (consoleKey is >= ConsoleKey.A and <= ConsoleKey.Z)
    {
      return ((char)('a' + (consoleKey - ConsoleKey.A))).ToString();
    }

    if (consoleKey is >= ConsoleKey.D0 and <= ConsoleKey.D9)
    {
      if ((consoleModifiers & ConsoleModifiers.Shift) != 0 && ShiftedDigits.TryGetValue(consoleKey, out string? shifted))
      {
        consoleModifiers &= ~ConsoleModifiers.Shift;
        return shifted;
      }

      return ((char)('0' + (consoleKey - ConsoleKey.D0))).ToString();
    }

    if (OemGlyphs.TryGetValue(consoleKey, out (string Plain, string Shifted) glyph))
    {
      if ((consoleModifiers & ConsoleModifiers.Shift) != 0)
      {
        consoleModifiers &= ~ConsoleModifiers.Shift;
        return glyph.Shifted;
      }

      return glyph.Plain;
    }

    return consoleKey.ToString();
  }
}
