#region Purpose
// Enum classifying completion candidates (command, option, parameter, file, and so on).
#endregion

#region Design
// - Command is a literal route segment, Option a long or short flag, Parameter a generic value.
// - File and Directory delegate to the shell's own file and directory completion.
// - Enum offers the member names of an enum parameter.
// - Custom is reserved for candidates from a user ICompletionSource; no code emits it yet.
#endregion

namespace TimeWarp.Nuru;

public enum CompletionType
{
  Command,

  Option,

  Parameter,

  File,

  Directory,

  Enum,

  Custom
}
