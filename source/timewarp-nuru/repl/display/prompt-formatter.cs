#region Purpose
// Formats REPL prompts and related display elements according to ReplOptions.
#endregion

#region Design
// - Format(prompt, enableColors, promptColor): prompt and color must be non-empty; with colors off
//   the prompt is returned unstyled.
// - Format(options): options must be non-null; prompt text and color flags come from ReplOptions.
#endregion

namespace TimeWarp.Nuru;

internal static class PromptFormatter
{
  public static string Format(string prompt, bool enableColors, string promptColor)
  {
    ArgumentException.ThrowIfNullOrEmpty(prompt);
    ArgumentException.ThrowIfNullOrEmpty(promptColor);

    return enableColors ? prompt.WithStyle(promptColor) : prompt;
  }

  public static string Format(ReplOptions replOptions)
  {
    ArgumentNullException.ThrowIfNull(replOptions);

    return Format(replOptions.Prompt, replOptions.EnableColors, replOptions.PromptColor);
  }
}
