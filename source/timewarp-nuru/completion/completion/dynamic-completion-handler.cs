#region Purpose
// Handles the `__complete` callback route that shells call to get dynamic completion candidates.
#endregion

#region Design
// Output follows the Cobra completion protocol: one candidate per line (value, optional TAB and
// description), then a final ":<directive>" line. Diagnostics go to stderr so they never reach the
// shell. Resolution order is a source registered for the parameter name, then for the parameter
// type, then the generator-emitted provider, which is the reflection-free path.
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
    CompletionContext context,
    CompletionSourceRegistry registry,
    IShellCompletionProvider provider,
    ITerminal terminal
  )
  {
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(registry);
    ArgumentNullException.ThrowIfNull(provider);
    ArgumentNullException.ThrowIfNull(terminal);

    List<CompletionCandidate> items = [.. GetCompletions(context, registry, provider)];

    CompletionDirective directive = ResolveDirective(items);

    foreach (CompletionCandidate item in items)
    {
      if (string.IsNullOrEmpty(item.Value))
      {
        continue;
      }

      if (!string.IsNullOrEmpty(item.Description))
      {
        terminal.WriteLine($"{item.Value}\t{item.Description}");
      }
      else
      {
        terminal.WriteLine(item.Value);
      }
    }

    terminal.WriteLine($":{(int)directive}");

    terminal.WriteErrorLine($"Completion ended with directive: {directive}");

    return 0;
  }

  public static CompletionDirective ResolveDirective(IEnumerable<CompletionCandidate> candidates)
  {
    ArgumentNullException.ThrowIfNull(candidates);

    CompletionDirective directive = CompletionDirective.None;
    bool wantsFiles = false;
    bool wantsDirectories = false;

    foreach (CompletionCandidate candidate in candidates)
    {
      directive |= candidate.Directive;
      wantsFiles |= candidate.Type == CompletionType.File;
      wantsDirectories |= candidate.Type == CompletionType.Directory;
    }

    if (!wantsFiles && !wantsDirectories)
    {
      directive |= CompletionDirective.NoFileComp;
    }
    else if (wantsDirectories && !wantsFiles)
    {
      directive |= CompletionDirective.FilterDirs;
    }

    return directive;
  }

  private static IEnumerable<CompletionCandidate> GetCompletions
  (
    CompletionContext context,
    CompletionSourceRegistry registry,
    IShellCompletionProvider provider
  )
  {
    if (provider.TryGetParameterInfo(context.CursorPosition, context.Args, out string? paramName, out Type? paramType))
    {
      if (paramName is not null)
      {
        ICompletionSource? customSource = registry.GetSourceForParameter(paramName);
        if (customSource is not null)
        {
          return customSource.GetCompletions(context);
        }
      }

      if (paramType is not null)
      {
        ICompletionSource? typeSource = registry.GetSourceForType(paramType);
        if (typeSource is not null)
        {
          return typeSource.GetCompletions(context);
        }
      }
    }

    return provider.GetCompletions(context.CursorPosition, context.Args);
  }
}
