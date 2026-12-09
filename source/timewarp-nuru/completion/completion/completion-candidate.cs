#region Purpose
// Record for a single shell-completion suggestion: value, description, and kind.
#endregion

#region Design
// - Value is what the shell inserts; Description is shown in the completion menu when present.
// - File and Directory candidates enable the shell's own path completion; an empty Value makes the
//   candidate a pure delegation marker that is not written to the output.
// - Directive flags from all candidates are combined into the final directive line the shell reads.
// - ParameterType carries the constraint name (for example "int") for parameter candidates.
#endregion

namespace TimeWarp.Nuru;

public record CompletionCandidate(
  string Value,
  string? Description,
  CompletionType CompletionType,
  string? ParameterType = null,
  CompletionDirective CompletionDirective = CompletionDirective.None
);
