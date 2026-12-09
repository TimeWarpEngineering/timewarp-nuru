#region Purpose
// Contract for runtime sources that supply completion candidates for a parameter.
#endregion

#region Design
// The extension point for dynamic values the generator cannot know at compile time. Sources are
// consulted only for the parameter under the cursor and replace, not extend, the static candidates.
// CompletionDirective is a flags enum (NoFileComp 4, NoSpace 8, FilterDirs 16,
// KeepOrder 64) and are written to the shell as the final ":<n>" line of the protocol output.
// - NoFileComp suppresses the shell's file fallback (use for non-file values such as environment
//   names). NoSpace keeps the cursor on the word so the user can keep typing a prefix. FilterDirs
//   limits the file fallback to directories and is set automatically for directory-only candidates.
//   KeepOrder stops the shell sorting alphabetically (use when order is meaningful). None allows
//   file completion as the fallback.
// - The values mirror Cobra's completion directives.
#endregion

namespace TimeWarp.Nuru;

public interface ICompletionSource
{
  IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext);
}

[Flags]
public enum CompletionDirective
{
  None = 0,

  NoFileComp = 4,

  NoSpace = 8,

  FilterDirs = 16,

  KeepOrder = 64,
}
