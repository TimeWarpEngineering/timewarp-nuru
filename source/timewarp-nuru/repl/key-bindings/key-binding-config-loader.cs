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
    catch (KeyBindingConfigException exception)
    {
      throw new KeyBindingConfigException
      (
        $"Key binding config '{path}': {exception.Message}",
        exception
      );
    }
  }

  public static CustomKeyBindingProfile LoadFromJson(string json)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(json);
    KeyBindingConfig config = Deserialize(json);
    return Build(config, json);
  }

  public static CustomKeyBindingProfile LoadDefault() => Load(CreateDefaultSearch());

  public static CustomKeyBindingProfile Load(KeyBindingConfigSearch search)
  {
    if (TryLoad(search, out IKeyBindingProfile? profile) && profile is CustomKeyBindingProfile custom)
    {
      return custom;
    }

    throw new KeyBindingConfigException
    (
      "No key binding config file was found. Set NURU_KEYBINDINGS, or create ./.nuru/keybindings.json, or ~/.nuru/keybindings.json."
    );
  }

  public static bool TryLoadDefault(out IKeyBindingProfile? profile) =>
    TryLoad(CreateDefaultSearch(), out profile);

  public static bool TryLoadDefault(ILogger logger, out IKeyBindingProfile? profile) =>
    TryLoad(CreateDefaultSearch(), logger, out profile);

  public static bool TryLoad(KeyBindingConfigSearch search, out IKeyBindingProfile? profile) =>
    TryLoad(search, logger: null, out profile);

  public static bool TryLoad
  (
    KeyBindingConfigSearch search,
    ILogger? logger,
    out IKeyBindingProfile? profile
  )
  {
    foreach (string path in GetCandidatePaths(search))
    {
      if (!File.Exists(path))
      {
        continue;
      }

      profile = LoadFromFile(path);
      if (logger is not null)
      {
        ReplLoggerMessages.KeyBindingConfigLoaded(logger, path, null);
      }

      return true;
    }

    profile = null;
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

  public static IReadOnlyList<string> GetCandidatePaths(KeyBindingConfigSearch search)
  {
    List<string> paths = [];

    if (!string.IsNullOrWhiteSpace(search.EnvironmentVariablePath))
    {
      string environmentPath = search.EnvironmentVariablePath.Trim();
      if (Directory.Exists(environmentPath))
      {
        throw new KeyBindingConfigException
        (
          $"NURU_KEYBINDINGS points at a directory, not a file: '{environmentPath}'."
        );
      }

      paths.Add(environmentPath);
    }

    if (!string.IsNullOrWhiteSpace(search.ProjectDirectory))
    {
      paths.Add(Path.Combine(search.ProjectDirectory, ConfigDirectoryName, ConfigFileName));
    }

    if (!string.IsNullOrWhiteSpace(search.UserProfileDirectory))
    {
      paths.Add(Path.Combine(search.UserProfileDirectory, ConfigDirectoryName, ConfigFileName));
    }

    return paths;
  }

  public static IKeyBindingProfile ResolveStartupProfile
  (
    object? configuredProfile,
    string? profileName,
    KeyBindingConfigSearch search,
    ILogger? logger = null
  )
  {
    if (configuredProfile is IKeyBindingProfile explicitProfile)
    {
      return explicitProfile;
    }

    string name = string.IsNullOrWhiteSpace(profileName) ? "Default" : profileName;
    if (!string.Equals(name, "Default", StringComparison.Ordinal))
    {
      return KeyBindingProfileFactory.GetProfile(name);
    }

    if (TryLoad(search, logger, out IKeyBindingProfile? discovered) && discovered is not null)
    {
      return discovered;
    }

    return KeyBindingProfileFactory.GetProfile(name);
  }

  private static KeyBindingConfig Deserialize(string json)
  {
    try
    {
      KeyBindingConfig? config = JsonSerializer.Deserialize
      (
        json,
        KeyBindingConfigJsonSerializerContext.Default.KeyBindingConfig
      );

      if (config is null)
      {
        throw new KeyBindingConfigException("Key binding config JSON must be an object.");
      }

      return config;
    }
    catch (JsonException exception)
    {
      long line = (exception.LineNumber ?? 0) + 1;
      long column = (exception.BytePositionInLine ?? 0) + 1;
      throw new KeyBindingConfigException
      (
        $"Line {line}, column {column}: Invalid key binding JSON. {exception.Message}",
        exception
      );
    }
  }

  private static CustomKeyBindingProfile Build(KeyBindingConfig config, string json)
  {
    IKeyBindingProfile? baseProfile = ResolveBaseProfile(config.BaseProfile, json);
    CustomKeyBindingProfile profile = baseProfile is null
      ? new CustomKeyBindingProfile()
      : new CustomKeyBindingProfile(baseProfile);

    string name = config.Name?.Trim() ?? string.Empty;
    if (name.Length > 0)
    {
      profile.WithName(name);
    }
    else if (baseProfile is not null)
    {
      profile.WithName(baseProfile.Name);
    }

    foreach (string removal in config.Removals ?? [])
    {
      (ConsoleKey key, ConsoleModifiers modifiers) = ParseCombo(removal, json);
      profile.Remove(key, modifiers);
    }

    ApplyMap(profile, config.Overrides, json);
    ApplyMap(profile, config.Additions, json);

    foreach (string exitKey in config.ExitKeys ?? [])
    {
      (ConsoleKey key, ConsoleModifiers modifiers) = ParseCombo(exitKey, json);
      profile.MarkExitKey(key, modifiers);
    }

    return profile;
  }

  private static void ApplyMap
  (
    CustomKeyBindingProfile profile,
    Dictionary<string, string>? map,
    string json
  )
  {
    if (map is null)
    {
      return;
    }

    foreach (KeyValuePair<string, string> pair in map)
    {
      if (string.IsNullOrWhiteSpace(pair.Key))
      {
        throw new KeyBindingConfigException("A key combination string is missing.");
      }

      if (string.IsNullOrWhiteSpace(pair.Value))
      {
        int line = FindLineNumber(json, pair.Key);
        throw new KeyBindingConfigException
        (
          $"Line {line}: Key '{pair.Key}' is missing an action name."
        );
      }

      (ConsoleKey key, ConsoleModifiers modifiers) = ParseCombo(pair.Key, json);
      string actionName = pair.Value.Trim();
      EnsureKnownAction(actionName, json);
      string capturedAction = actionName;
      profile.Override
      (
        key,
        modifiers,
        reader => KeyBindingActionRegistry.GetAction(capturedAction, reader)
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
    catch (ArgumentException exception)
    {
      int line = FindLineNumber(json, trimmed);
      throw new KeyBindingConfigException($"Line {line}: {exception.Message}", exception);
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
    catch (KeyBindingConfigException exception)
    {
      int line = FindLineNumber(json, combination.Trim());
      throw new KeyBindingConfigException($"Line {line}: {exception.Message}", exception);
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
