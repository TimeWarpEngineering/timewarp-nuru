#region Purpose
// ConsoleRedirect redirects process writers for a host session and restores them when it ends.
// NuruConsoleRouter sends captured writes to the current call's terminal.
#endregion

#region Design
// MCP sends stray stdout writes to stderr so they cannot corrupt the stdio protocol stream.
// A detached daemon discards uncaptured writes because its launching terminal can disappear.
// Swapping Console.Out per call cannot work with concurrent calls: the writer is process-wide. Instead the
// router is installed once as Console.Out and Console.Error (wrapping whatever writers were there) and picks
// the destination on every write from NuruCallContext.Current: the call's terminal Out/Error when the call
// captures the console, the wrapped writer otherwise. Console.SetOut wraps it in a synchronized writer, so
// writes from concurrent calls do not interleave mid-call. A host that later replaces Console.Out (an MCP
// stdio host restoring its writers) drops the router; the next capturing call installs it again.
// Console.SetOut wraps the router in a synchronized writer, so the router is not what Console.Out returns
// afterwards: the installed writers are remembered in a weak table to tell whether it is already installed.
// Installation is process-wide and intentionally never undone (CA2000, CA2213 and RS0030 are suppressed for
// that reason: the wrapped writer belongs to the process console, not to the router).
#endregion

namespace TimeWarp.Nuru;

#pragma warning disable RS0030 // Routing the process console writers is this type's purpose; see Design.
#pragma warning disable CA2213 // The wrapped writer belongs to the process console, not to the router.
internal sealed class NuruConsoleRouter : TextWriter
{
  private const string ForwardsToTarget = "Forwards to the routed writer; the base TextWriter would write the text again.";

  private static readonly Lock InstallLock = new();

  private readonly TextWriter FallbackTextWriter;
  private readonly bool IsError;

  private NuruConsoleRouter(TextWriter fallbackTextWriter, bool isError)
    : base(CultureInfo.InvariantCulture)
  {
    FallbackTextWriter = fallbackTextWriter;
    IsError = isError;
  }

  public override Encoding Encoding => FallbackTextWriter.Encoding;

  private TextWriter TargetTextWriter
  {
    get
    {
      if (NuruCallContext.CurrentNuruCallContext is not { CaptureConsole: true } nuruCallContext)
        return FallbackTextWriter;

      return IsError ? nuruCallContext.Terminal.Error : nuruCallContext.Terminal.Out;
    }
  }

  public static void EnsureInstalled()
  {
    if (IsRouted(Console.Out) && IsRouted(Console.Error))
      return;

    lock (InstallLock)
    {
      if (!IsRouted(Console.Out))
      {
#pragma warning disable CA2000 // Installed for the life of the process.
        Console.SetOut(new NuruConsoleRouter(Console.Out, isError: false));
        RoutedWritersConditionalWeakTable.AddOrUpdate(Console.Out, Marker);
      }

      if (!IsRouted(Console.Error))
      {
        Console.SetError(new NuruConsoleRouter(Console.Error, isError: true));
#pragma warning restore CA2000
        RoutedWritersConditionalWeakTable.AddOrUpdate(Console.Error, Marker);
      }
    }
  }

  private static readonly ConditionalWeakTable<TextWriter, object> RoutedWritersConditionalWeakTable = [];

  private static readonly object Marker = new();

  private static bool IsRouted(TextWriter textWriter) => textWriter is NuruConsoleRouter || RoutedWritersConditionalWeakTable.TryGetValue(textWriter, out _);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void Write(char value) => TargetTextWriter.Write(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void Write(string? value) => TargetTextWriter.Write(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void Write(char[] buffer, int index, int count) => TargetTextWriter.Write(buffer, index, count);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void Write(ReadOnlySpan<char> buffer) => TargetTextWriter.Write(buffer);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void WriteLine() => TargetTextWriter.WriteLine();

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void WriteLine(string? value) => TargetTextWriter.WriteLine(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void WriteLine(ReadOnlySpan<char> buffer) => TargetTextWriter.WriteLine(buffer);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteAsync(char value) => TargetTextWriter.WriteAsync(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteAsync(string? value) => TargetTextWriter.WriteAsync(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteAsync(char[] buffer, int index, int count) => TargetTextWriter.WriteAsync(buffer, index, count);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) => TargetTextWriter.WriteAsync(buffer, cancellationToken);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteLineAsync() => TargetTextWriter.WriteLineAsync();

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteLineAsync(string? value) => TargetTextWriter.WriteLineAsync(value);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) => TargetTextWriter.WriteLineAsync(buffer, cancellationToken);

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override void Flush() => TargetTextWriter.Flush();

  [TimeWarp.SourceGenerators.OmitsBaseCall(ForwardsToTarget)]
  public override Task FlushAsync() => TargetTextWriter.FlushAsync();
}
#pragma warning restore CA2213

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
