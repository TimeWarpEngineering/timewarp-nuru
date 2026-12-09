#region Purpose
// The ITerminal generated DI injects: it forwards every member to the running call's terminal.
#endregion

#region Design
// Services are built once (singletons) or before a call starts, so the terminal they hold must not be a
// particular call's terminal. This one reads NuruApp.Terminal on every member, which is the current
// NuruCallContext's terminal during a call and the app's own terminal otherwise. Events subscribe on the
// terminal that is current when they are added.
#endregion

namespace TimeWarp.Nuru;

[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class NuruCallTerminal : ITerminal
{
  private readonly NuruApp App;

  public NuruCallTerminal(NuruApp app)
  {
    ArgumentNullException.ThrowIfNull(app);
    App = app;
  }

  private ITerminal Target => App.Terminal;

  public Encoding InputEncoding { get => Target.InputEncoding; set => Target.InputEncoding = value; }

  public Encoding OutputEncoding { get => Target.OutputEncoding; set => Target.OutputEncoding = value; }

  public bool IsInputRedirected => Target.IsInputRedirected;

  public bool IsOutputRedirected => Target.IsOutputRedirected;

  public bool IsErrorRedirected => Target.IsErrorRedirected;

  public TextReader In => Target.In;

  public TextWriter Out => Target.Out;

  public TextWriter Error => Target.Error;

  public int CursorLeft { get => Target.CursorLeft; set => Target.CursorLeft = value; }

  public int CursorTop { get => Target.CursorTop; set => Target.CursorTop = value; }

  public bool CursorVisible { get => Target.CursorVisible; set => Target.CursorVisible = value; }

  public int WindowWidth => Target.WindowWidth;

  public int WindowHeight => Target.WindowHeight;

  public int BufferWidth => Target.BufferWidth;

  public int BufferHeight => Target.BufferHeight;

  public bool IsInteractive => Target.IsInteractive;

  public bool SupportsColor => Target.SupportsColor;

  public bool SupportsHyperlinks => Target.SupportsHyperlinks;

  public ConsoleColor ForegroundColor { get => Target.ForegroundColor; set => Target.ForegroundColor = value; }

  public ConsoleColor BackgroundColor { get => Target.BackgroundColor; set => Target.BackgroundColor = value; }

  public bool TreatControlCAsInput { get => Target.TreatControlCAsInput; set => Target.TreatControlCAsInput = value; }

  public string Title { get => Target.Title; set => Target.Title = value; }

  public bool KeyAvailable => Target.KeyAvailable;

  public event ConsoleCancelEventHandler? CancelKeyPress
  {
    add => Target.CancelKeyPress += value;
    remove => Target.CancelKeyPress -= value;
  }

  public ITerminal Write(string message)
  {
    Target.Write(message);
    return this;
  }

  public ITerminal WriteLine(string? message = null)
  {
    Target.WriteLine(message);
    return this;
  }

  public ITerminal WriteErrorLine(string? message = null)
  {
    Target.WriteErrorLine(message);
    return this;
  }

  IConsole IConsole.Write(string message) => Write(message);

  IConsole IConsole.WriteLine(string? message) => WriteLine(message);

  IConsole IConsole.WriteErrorLine(string? message) => WriteErrorLine(message);

  public Task WriteLineAsync(string? message = null) => Target.WriteLineAsync(message);

  public Task WriteErrorLineAsync(string? message = null) => Target.WriteErrorLineAsync(message);

  public string? ReadLine() => Target.ReadLine();

  public int Read() => Target.Read();

  public ConsoleKeyInfo ReadKey() => Target.ReadKey();

  public ConsoleKeyInfo ReadKey(bool intercept) => Target.ReadKey(intercept);

  public Stream OpenStandardInput() => Target.OpenStandardInput();

  public Stream OpenStandardOutput() => Target.OpenStandardOutput();

  public Stream OpenStandardError() => Target.OpenStandardError();

  public void SetIn(TextReader reader) => Target.SetIn(reader);

  public void SetOut(TextWriter writer) => Target.SetOut(writer);

  public void SetError(TextWriter writer) => Target.SetError(writer);

  public void SetCursorPosition(int left, int top) => Target.SetCursorPosition(left, top);

  public (int Left, int Top) GetCursorPosition() => Target.GetCursorPosition();

  public void ResetColor() => Target.ResetColor();

  public void Clear() => Target.Clear();

  public void Beep() => Target.Beep();

  public void Beep(int frequency, int duration) => Target.Beep(frequency, duration);
}
