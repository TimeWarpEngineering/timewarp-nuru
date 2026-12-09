#region Purpose
// Generates the per-shell completion scripts that call back into the app through `__complete`.
#endregion

#region Design
// Scripts are embedded templates with {{APP_NAME}} substituted, so the shell side stays plain shell
// code and is editable without touching C#. Every shell script calls back into the app through
// __complete rather than baking a command list in, so installed scripts do not go stale when routes
// change. The PowerShell template also embeds the process path, escaped for single quotes.
// - GenerateBash, GenerateZsh, GenerateFish and GeneratePowerShell take the app name; the PowerShell
//   script also embeds Environment.ProcessPath (falling back to the app name).
// - In a single-quoted PowerShell literal only ' is special and is doubled.
#endregion

namespace TimeWarp.Nuru;

public static class DynamicCompletionScriptGenerator
{
  private const string BashTemplateName = "TimeWarp.Nuru.completion.completion.templates.bash-completion-dynamic.sh";
  private const string ZshTemplateName = "TimeWarp.Nuru.completion.completion.templates.zsh-completion-dynamic.zsh";
  private const string PwshTemplateName = "TimeWarp.Nuru.completion.completion.templates.pwsh-completion-dynamic.ps1";
  private const string FishTemplateName = "TimeWarp.Nuru.completion.completion.templates.fish-completion-dynamic.fish";

  public static string GenerateBash(string appName)
  {
    string template = LoadEmbeddedResource(BashTemplateName);
    return template.Replace("{{APP_NAME}}", appName, StringComparison.Ordinal);
  }

  public static string GenerateZsh(string appName)
  {
    string template = LoadEmbeddedResource(ZshTemplateName);
    return template.Replace("{{APP_NAME}}", appName, StringComparison.Ordinal);
  }

  public static string GeneratePowerShell(string appName)
  {
    string template = LoadEmbeddedResource(PwshTemplateName);
    string appPath = Environment.ProcessPath ?? appName;
    return template
      .Replace("{{APP_NAME}}", appName, StringComparison.Ordinal)
      .Replace("{{APP_PATH}}", EscapePowerShellSingleQuoted(appPath), StringComparison.Ordinal);
  }

  internal static string EscapePowerShellSingleQuoted(string value)
  {
    ArgumentNullException.ThrowIfNull(value);
    return value.Replace("'", "''", StringComparison.Ordinal);
  }

  public static string GenerateFish(string appName)
  {
    string template = LoadEmbeddedResource(FishTemplateName);
    return template.Replace("{{APP_NAME}}", appName, StringComparison.Ordinal);
  }

  private static string LoadEmbeddedResource(string resourceName)
  {
    Assembly assembly = typeof(DynamicCompletionScriptGenerator).Assembly;
    using Stream? stream = assembly.GetManifestResourceStream(resourceName);

    if (stream is null)
    {
      throw new InvalidOperationException(
        $"Embedded resource '{resourceName}' not found. " +
        $"Available resources: {string.Join(", ", assembly.GetManifestResourceNames())}"
      );
    }

    using StreamReader streamReader = new(stream);
    return streamReader.ReadToEnd();
  }
}
