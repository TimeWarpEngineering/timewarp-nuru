#region Purpose
// Handles the `__complete` callback route that shells call to get dynamic completion candidates.
#endregion

#region Design
// Output follows the Cobra completion protocol: one candidate per line (value, optional TAB and
// description), then a final ":<directive>" line. Diagnostics go to stderr so they never reach the
// shell. Resolution order is a source registered for the parameter name, then for the parameter
// type, then the generator-emitted provider, which is the reflection-free path.
// Words starting with '-' go straight to the generated provider so options still complete
// when a positional parameter has a registered source.
// ResolveDirective turns File/Directory candidates into delegation to the shell's own
// path completion and otherwise suppresses file completion.
// - HandleCompletion always returns 0. Candidates with an empty value are skipped in the output; they
//   exist only to carry a delegation directive. The diagnostic line goes to stderr.
// - ResolveDirective ORs the candidates' own directives, adds NoFileComp unless a File or Directory
//   candidate is present, and adds FilterDirs when only directory candidates ask for path completion.
#endregion

namespace TimeWarp.Nuru;

public static class DynamicCompletionHandler
{
  public static int HandleCompletion
  (
    CompletionContext completionContext,
    CompletionSourceRegistry completionSourceRegistry,
    IShellCompletionProvider shellCompletionProvider,
    ITerminal terminal
  )
  {
    ArgumentNullException.ThrowIfNull(completionContext);
    ArgumentNullException.ThrowIfNull(completionSourceRegistry);
    ArgumentNullException.ThrowIfNull(shellCompletionProvider);
    ArgumentNullException.ThrowIfNull(terminal);

    List<CompletionCandidate> items = [.. GetCompletions(completionContext, completionSourceRegistry, shellCompletionProvider)];

    CompletionDirective completionDirective = ResolveDirective(items);

    foreach (CompletionCandidate itemCompletionCandidate in items)
    {
      if (string.IsNullOrEmpty(itemCompletionCandidate.Value))
      {
        continue;
      }

      if (!string.IsNullOrEmpty(itemCompletionCandidate.Description))
      {
        terminal.WriteLine($"{itemCompletionCandidate.Value}\t{itemCompletionCandidate.Description}");
      }
      else
      {
        terminal.WriteLine(itemCompletionCandidate.Value);
      }
    }

    terminal.WriteLine($":{(int)completionDirective}");

    terminal.WriteErrorLine($"Completion ended with directive: {completionDirective}");

    return 0;
  }

  public static CompletionDirective ResolveDirective(IEnumerable<CompletionCandidate> candidates)
  {
    ArgumentNullException.ThrowIfNull(candidates);

    CompletionDirective completionDirective = CompletionDirective.None;
    bool wantsFiles = false;
    bool wantsDirectories = false;

    foreach (CompletionCandidate completionCandidate in candidates)
    {
      completionDirective |= completionCandidate.CompletionDirective;
      wantsFiles |= completionCandidate.CompletionType == CompletionType.File;
      wantsDirectories |= completionCandidate.CompletionType == CompletionType.Directory;
    }

    if (!wantsFiles && !wantsDirectories)
    {
      completionDirective |= CompletionDirective.NoFileComp;
    }
    else if (wantsDirectories && !wantsFiles)
    {
      completionDirective |= CompletionDirective.FilterDirs;
    }

    return completionDirective;
  }

  internal static IEnumerable<CompletionCandidate> GetCompletions
  (
    CompletionContext completionContext,
    CompletionSourceRegistry completionSourceRegistry,
    IShellCompletionProvider shellCompletionProvider
  )
  {
    int cursorIndex = completionContext.CursorPosition;
    bool completingOption = cursorIndex >= 0 && cursorIndex < completionContext.Args.Length &&
      completionContext.Args[cursorIndex].StartsWith('-', StringComparison.Ordinal);
    if (!completingOption && shellCompletionProvider.TryGetParameterInfo(completionContext.CursorPosition, completionContext.Args, out string? paramName, out Type? paramType))
    {
      if (paramName is not null)
      {
        ICompletionSource? customCompletionSource = completionSourceRegistry.GetSourceForParameter(paramName);
        if (customCompletionSource is not null)
        {
          return customCompletionSource.GetCompletions(completionContext);
        }
      }

      if (paramType is not null)
      {
        ICompletionSource? typeCompletionSource = completionSourceRegistry.GetSourceForType(paramType);
        if (typeCompletionSource is not null)
        {
          return typeCompletionSource.GetCompletions(completionContext);
        }
      }
    }

    return shellCompletionProvider.GetCompletions(completionContext.CursorPosition, completionContext.Args);
  }
}
