#region Purpose
// Redirects the process console writers; the only place the daemon package touches Console.
#endregion

#region Design
// Console is banned in favor of ITerminal (BannedSymbols.txt); this type suppresses RS0030 because
// redirection is its purpose. A detached server must not write to inherited streams, so it points the
// process writers at nothing for its whole life. Calls never swap the console: each call's console
// writes go to its own terminal through NuruCallContext. Redirect returns the previous writers and
// Restore puts them back.
#endregion

namespace TimeWarp.Nuru.Daemon;

#pragma warning disable RS0030 // Console redirection is this type's purpose; see remarks.
internal static class ConsoleRedirect
{
  public static (TextWriter Out, TextWriter Error) Redirect(TextWriter outputTextWriter, TextWriter errorTextWriter)
  {
    (TextWriter Out, TextWriter Error) previous = (Console.Out, Console.Error);
    Console.SetOut(outputTextWriter);
    Console.SetError(errorTextWriter);
    return previous;
  }

  public static void Restore((TextWriter Out, TextWriter Error) previous)
  {
    Console.SetOut(previous.Out);
    Console.SetError(previous.Error);
  }
}
#pragma warning restore RS0030
