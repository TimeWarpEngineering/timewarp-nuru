#region Purpose
// Redirects the process console writers; the only place the MCP host package touches Console.
#endregion

#region Design
// Console is banned in favor of ITerminal (BannedSymbols.txt); an MCP stdio host is the exception
// because stdout carries the protocol. For the server's whole life stray console writes go to
// stderr (RedirectOutToError); Redirect returns the previous writers and Restore puts them back.
// Individual calls never swap the console: each call's console writes go to its own result through
// NuruCallContext.CaptureConsole.
#endregion

namespace TimeWarp.Nuru.McpHost;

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

  public static (TextWriter Out, TextWriter Error) RedirectOutToError() => Redirect(Console.Error, Console.Error);

  public static void Restore((TextWriter Out, TextWriter Error) previous)
  {
    Console.SetOut(previous.Out);
    Console.SetError(previous.Error);
  }
}
#pragma warning restore RS0030
