#region Purpose
// Contract for generator-emitted static completion data for the shell and REPL.
#endregion

#region Design
// The generator emits an implementation of this interface from the compiled routes, so completion
// data is static and needs no reflection at run time. EmptyShellCompletionProvider is the fallback
// when an app has no generated provider. TryGetParameterInfo lets the handler offer a registered
// ICompletionSource for the parameter under the cursor before the static candidates are used.
#endregion

namespace TimeWarp.Nuru;

public interface IShellCompletionProvider
{
  IEnumerable<CompletionCandidate> GetCompletions(int cursorIndex, string[] words);

  bool IsKnownCommand(string token) => false;

  bool TryGetParameterInfo(int cursorIndex, string[] words, out string? parameterName, out Type? parameterType)
  {
    parameterName = null;
    parameterType = null;
    return false;
  }
}

public sealed class EmptyShellCompletionProvider : IShellCompletionProvider
{
  public static readonly EmptyShellCompletionProvider SharedEmptyShellCompletionProvider = new();

  private EmptyShellCompletionProvider() { }

  public IEnumerable<CompletionCandidate> GetCompletions(int cursorIndex, string[] words) => [];

  public bool TryGetParameterInfo(int cursorIndex, string[] words, out string? parameterName, out Type? parameterType)
  {
    parameterName = null;
    parameterType = null;
    return false;
  }
}
