#region Purpose
// Exception type reported when a key binding JSON config is missing, unreadable, or invalid.
#endregion

#region Design
// JSON shape for keybindings.json, deserialized through a source-generated context so the config
// path works under AOT and trimming. UnmappedMemberHandling.Disallow makes a misspelled key such as
// "overide" an error instead of a silently dead setting. Properties are mutable collections only
// because System.Text.Json assigns them while reading; the analyzer suppressions record that.
// Comments and trailing commas are allowed so users can annotate hand-edited files.
// KeyBindingConfigException messages for parse and validation failures include a 1-based line
// number when the source text can be located.
// Application order is removals, overrides, additions, then exit keys: an addition wins over an
// override of the same key, and removals also drop exit-key status. An exit key still needs a
// binding from the base profile, overrides, or additions. The profile name defaults to the base
// profile name when omitted.
#endregion

namespace TimeWarp.Nuru;

public sealed class KeyBindingConfigException : Exception
{
  public KeyBindingConfigException()
  {
  }

  public KeyBindingConfigException(string message)
    : base(message)
  {
  }

  public KeyBindingConfigException(string message, Exception innerException)
    : base(message, innerException)
  {
  }
}

[SuppressMessage(
  "Design",
  "CA2227:Collection properties should be read only",
  Justification = "System.Text.Json assigns these collections while reading a config file.")]
[SuppressMessage(
  "Design",
  "CA1002:Do not expose generic lists",
  Justification = "The JSON document shape is a list of key combination strings.")]
public sealed class KeyBindingConfig
{
  public string? Name { get; set; }

  public string? BaseProfile { get; set; }

  public Dictionary<string, string>? Overrides { get; set; }

  public Dictionary<string, string>? Additions { get; set; }

  public List<string>? Removals { get; set; }

  public List<string>? ExitKeys { get; set; }
}

[JsonSerializable(typeof(KeyBindingConfig))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(List<string>))]
[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
  PropertyNameCaseInsensitive = true,
  AllowTrailingCommas = true,
  ReadCommentHandling = JsonCommentHandling.Skip,
  UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
internal partial class KeyBindingConfigJsonSerializerContext : JsonSerializerContext;
