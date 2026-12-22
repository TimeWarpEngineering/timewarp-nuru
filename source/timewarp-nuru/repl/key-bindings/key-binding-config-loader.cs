#region Purpose
// Locates and loads keybindings.json (env var, project, user) and turns it into a key binding profile.
#endregion

#region Design
// Search precedence: NURU_KEYBINDINGS (explicit file path), then ./.nuru/keybindings.json, then
// ~/.nuru/keybindings.json. Missing files are skipped and the first existing file is loaded; an
// invalid file or unknown action fails with KeyBindingConfigException and does not fall through.
// NURU_KEYBINDINGS pointing at a directory is an error. The loaded path is logged at Debug.
// ResolveStartupProfile precedence: an IKeyBindingProfile instance wins; a profile name other than
// Default selects that built-in and skips config files; otherwise config files are searched and
// the Default profile is the fallback.
#endregion

namespace TimeWarp.Nuru;

public readonly record struct KeyBindingConfigSearch
(
  string? EnvironmentVariablePath,
  string? ProjectDirectory,
  string? UserProfileDirectory
);

public static class KeyBindingConfigLoader
{
  public const string EnvironmentVariableName = "NURU_KEYBINDINGS";

  public const string ConfigDirectoryName = ".nuru";

  public const string ConfigFileName = "keybindings.json";

  public static CustomKeyBindingProfile LoadFromFile(string path)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);

    if (!File.Exists(path))
    {
      throw new KeyBindingConfigException($"Key binding config file was not found: '{path}'.");
    }

    string json;
    try
    {
      json = File.ReadAllText(path);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
      throw new KeyBindingConfigException
      (
        $"Could not read key binding config '{path}': {exception.Message}",
        exception
      );
    }

    try
    {
      return LoadFromJson(json);
    }
    catch (KeyBindingConfigException keyBindingConfigException)
    {
      throw new KeyBindingConfigException
      (
        $"Key binding config '{path}': {keyBindingConfigException.Message}",
        keyBindingConfigException
      );
    }
  }

  public static CustomKeyBindingProfile LoadFromJson(string json)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(json);
    KeyBindingConfig keyBindingConfig = Deserialize(json);
    return Build(keyBindingConfig, json);
  }

  public static CustomKeyBindingProfile LoadDefault() => Load(CreateDefaultSearch());

  public static CustomKeyBindingProfile Load(KeyBindingConfigSearch keyBindingConfigSearch)
  {
    if (TryLoad(keyBindingConfigSearch, out IKeyBindingProfile? keyBindingProfile) && keyBindingProfile is CustomKeyBindingProfile customKeyBindingProfile)
    {
      return customKeyBindingProfile;
    }

    throw new KeyBindingConfigException
    (
      "No key binding config file was found. Set NURU_KEYBINDINGS, or create ./.nuru/keybindings.json, or ~/.nuru/keybindings.json."
    );
  }

  public static bool TryLoadDefault(out IKeyBindingProfile? keyBindingProfile) =>
    TryLoad(CreateDefaultSearch(), out keyBindingProfile);

  public static bool TryLoadDefault(ILogger logger, out IKeyBindingProfile? keyBindingProfile) =>
    TryLoad(CreateDefaultSearch(), logger, out keyBindingProfile);

  public static bool TryLoad(KeyBindingConfigSearch keyBindingConfigSearch, out IKeyBindingProfile? keyBindingProfile) =>
    TryLoad(keyBindingConfigSearch, logger: null, out keyBindingProfile);

  public static bool TryLoad
  (
    KeyBindingConfigSearch keyBindingConfigSearch,
    ILogger? logger,
    out IKeyBindingProfile? keyBindingProfile
  )
  {
    foreach (string path in GetCandidatePaths(keyBindingConfigSearch))
    {
      if (!File.Exists(path))
      {
        continue;
      }

      keyBindingProfile = LoadFromFile(path);
      if (logger is not null)
      {
        ReplLoggerMessages.KeyBindingConfigLoaded(logger, path, null);
      }

      return true;
    }

    keyBindingProfile = null;
    return false;
  }

  public static KeyBindingConfigSearch CreateDefaultSearch()
  {
    string? userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    if (string.IsNullOrWhiteSpace(userProfile))
    {
      userProfile = null;
    }

    return new KeyBindingConfigSearch
    (
      Environment.GetEnvironmentVariable(EnvironmentVariableName),
      Directory.GetCurrentDirectory(),
      userProfile
    );
  }

  public static IReadOnlyList<string> GetCandidatePaths(KeyBindingConfigSearch keyBindingConfigSearch)
  {
    List<string> paths = [];

    if (!string.IsNullOrWhiteSpace(keyBindingConfigSearch.EnvironmentVariablePath))
    {
      string environmentPath = keyBindingConfigSearch.EnvironmentVariablePath.Trim();
      if (Directory.Exists(environmentPath))
      {
        throw new KeyBindingConfigException
        (
          $"NURU_KEYBINDINGS points at a directory, not a file: '{environmentPath}'."
        );
      }

      paths.Add(environmentPath);
    }

    if (!string.IsNullOrWhiteSpace(keyBindingConfigSearch.ProjectDirectory))
    {
      paths.Add(Path.Combine(keyBindingConfigSearch.ProjectDirectory, ConfigDirectoryName, ConfigFileName));
    }

    if (!string.IsNullOrWhiteSpace(keyBindingConfigSearch.UserProfileDirectory))
    {
      paths.Add(Path.Combine(keyBindingConfigSearch.UserProfileDirectory, ConfigDirectoryName, ConfigFileName));
    }

    return paths;
  }

  public static IKeyBindingProfile ResolveStartupProfile
  (
    object? configuredProfile,
    string? profileName,
    KeyBindingConfigSearch keyBindingConfigSearch,
    ILogger? logger = null
  )
  {
    if (configuredProfile is IKeyBindingProfile explicitKeyBindingProfile)
    {
      return explicitKeyBindingProfile;
    }

    string name = string.IsNullOrWhiteSpace(profileName) ? "Default" : profileName;
    if (!string.Equals(name, "Default", StringComparison.Ordinal))
    {
      return KeyBindingProfileFactory.GetProfile(name);
    }

    if (TryLoad(keyBindingConfigSearch, logger, out IKeyBindingProfile? discoveredKeyBindingProfile) && discoveredKeyBindingProfile is not null)
    {
      return discoveredKeyBindingProfile;
    }

    return KeyBindingProfileFactory.GetProfile(name);
  }

  private static KeyBindingConfig Deserialize(string json)
  {
    try
    {
      KeyBindingConfig? keyBindingConfig = JsonSerializer.Deserialize
      (
        json,
        KeyBindingConfigJsonSerializerContext.Default.KeyBindingConfig
      );

      if (keyBindingConfig is null)
      {
        throw new KeyBindingConfigException("Key binding config JSON must be an object.");
      }

      return keyBindingConfig;
    }
    catch (JsonException jsonException)
    {
      long line = (jsonException.LineNumber ?? 0) + 1;
      long column = (jsonException.BytePositionInLine ?? 0) + 1;
      throw new KeyBindingConfigException
      (
        $"Line {line}, column {column}: Invalid key binding JSON. {jsonException.Message}",
        jsonException
      );
    }
  }

  private static CustomKeyBindingProfile Build(KeyBindingConfig keyBindingConfig, string json)
  {
    IKeyBindingProfile? baseKeyBindingProfile = ResolveBaseProfile(keyBindingConfig.BaseProfile, json);
    CustomKeyBindingProfile customKeyBindingProfile = baseKeyBindingProfile is null
      ? new CustomKeyBindingProfile()
      : new CustomKeyBindingProfile(baseKeyBindingProfile);

    string name = keyBindingConfig.Name?.Trim() ?? string.Empty;
    if (name.Length > 0)
    {
      customKeyBindingProfile.WithName(name);
    }
    else if (baseKeyBindingProfile is not null)
    {
      customKeyBindingProfile.WithName(baseKeyBindingProfile.Name);
    }

    foreach (string removal in keyBindingConfig.Removals ?? [])
    {
      (ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) = ParseCombo(removal, json);
      customKeyBindingProfile.Remove(consoleKey, consoleModifiers);
    }

    ApplyMap(customKeyBindingProfile, keyBindingConfig.Overrides, json);
    ApplyMap(customKeyBindingProfile, keyBindingConfig.Additions, json);

    foreach (string exitKey in keyBindingConfig.ExitKeys ?? [])
    {
      (ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) = ParseCombo(exitKey, json);
      customKeyBindingProfile.MarkExitKey(consoleKey, consoleModifiers);
    }

    return customKeyBindingProfile;
  }

  private static void ApplyMap
  (
    CustomKeyBindingProfile customKeyBindingProfile,
    Dictionary<string, string>? map,
    string json
  )
  {
    if (map is null)
    {
      return;
    }

    foreach (KeyValuePair<string, string> keyValuePair in map)
    {
      if (string.IsNullOrWhiteSpace(keyValuePair.Key))
      {
        throw new KeyBindingConfigException("A key combination string is missing.");
      }

      if (string.IsNullOrWhiteSpace(keyValuePair.Value))
      {
        int line = FindLineNumber(json, keyValuePair.Key);
        throw new KeyBindingConfigException
        (
          $"Line {line}: Key '{keyValuePair.Key}' is missing an action name."
        );
      }

      (ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) = ParseCombo(keyValuePair.Key, json);
      string actionName = keyValuePair.Value.Trim();
      EnsureKnownAction(actionName, json);
      string capturedAction = actionName;
      customKeyBindingProfile.Override
      (
        consoleKey,
        consoleModifiers,
        replConsoleReader => KeyBindingActionRegistry.GetAction(capturedAction, replConsoleReader)
      );
    }
  }

  private static IKeyBindingProfile? ResolveBaseProfile(string? baseProfile, string json)
  {
    if (string.IsNullOrWhiteSpace(baseProfile))
    {
      return null;
    }

    string trimmed = baseProfile.Trim();
    try
    {
      return KeyBindingProfileFactory.GetProfile(trimmed);
    }
    catch (ArgumentException argumentException)
    {
      int line = FindLineNumber(json, trimmed);
      throw new KeyBindingConfigException($"Line {line}: {argumentException.Message}", argumentException);
    }
  }

  private static void EnsureKnownAction(string actionName, string json)
  {
    if (KeyBindingActionRegistry.IsKnownAction(actionName))
    {
      return;
    }

    int line = FindLineNumber(json, actionName);
    throw new KeyBindingConfigException
    (
      $"Line {line}: Unknown key binding action '{actionName}'."
    );
  }

  private static (ConsoleKey Key, ConsoleModifiers Modifiers) ParseCombo(string combination, string json)
  {
    if (string.IsNullOrWhiteSpace(combination))
    {
      throw new KeyBindingConfigException("A key combination string is empty.");
    }

    try
    {
      return KeyBindingComboParser.Parse(combination);
    }
    catch (KeyBindingConfigException keyBindingConfigException)
    {
      int line = FindLineNumber(json, combination.Trim());
      throw new KeyBindingConfigException($"Line {line}: {keyBindingConfigException.Message}", keyBindingConfigException);
    }
  }

  private static int FindLineNumber(string json, string token)
  {
    string quoted = "\"" + token + "\"";
    int index = json.IndexOf(quoted, StringComparison.Ordinal);
    if (index < 0)
    {
      index = json.IndexOf(token, StringComparison.Ordinal);
    }

    if (index < 0)
    {
      return 1;
    }

    int line = 1;
    for (int i = 0; i < index; i++)
    {
      if (json[i] == '\n')
      {
        line++;
      }
    }

    return line;
  }
}
