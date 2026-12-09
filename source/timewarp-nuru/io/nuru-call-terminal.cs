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
  private readonly NuruApp NuruApp;

  public NuruCallTerminal(NuruApp nuruApp)
  {
    ArgumentNullException.ThrowIfNull(nuruApp);
    NuruApp = nuruApp;
  }

  private ITerminal TargetTerminal => NuruApp.Terminal;

  public Encoding InputEncoding { get => TargetTerminal.InputEncoding; set => TargetTerminal.InputEncoding = value; }

  public Encoding OutputEncoding { get => TargetTerminal.OutputEncoding; set => TargetTerminal.OutputEncoding = value; }

  public bool IsInputRedirected => TargetTerminal.IsInputRedirected;

  public bool IsOutputRedirected => TargetTerminal.IsOutputRedirected;

  public bool IsErrorRedirected => TargetTerminal.IsErrorRedirected;

  public TextReader In => TargetTerminal.In;

  public TextWriter Out => TargetTerminal.Out;

  public TextWriter Error => TargetTerminal.Error;

  public int CursorLeft { get => TargetTerminal.CursorLeft; set => TargetTerminal.CursorLeft = value; }

  public int CursorTop { get => TargetTerminal.CursorTop; set => TargetTerminal.CursorTop = value; }

  public bool CursorVisible { get => TargetTerminal.CursorVisible; set => TargetTerminal.CursorVisible = value; }

  public int WindowWidth => TargetTerminal.WindowWidth;

  public int WindowHeight => TargetTerminal.WindowHeight;

  public int BufferWidth => TargetTerminal.BufferWidth;

  public int BufferHeight => TargetTerminal.BufferHeight;

  public bool IsInteractive => TargetTerminal.IsInteractive;

  public bool SupportsColor => TargetTerminal.SupportsColor;

  public bool SupportsHyperlinks => TargetTerminal.SupportsHyperlinks;

  public ConsoleColor ForegroundColor { get => TargetTerminal.ForegroundColor; set => TargetTerminal.ForegroundColor = value; }

  public ConsoleColor BackgroundColor { get => TargetTerminal.BackgroundColor; set => TargetTerminal.BackgroundColor = value; }

  public bool TreatControlCAsInput { get => TargetTerminal.TreatControlCAsInput; set => TargetTerminal.TreatControlCAsInput = value; }

  public string Title { get => TargetTerminal.Title; set => TargetTerminal.Title = value; }

  public bool KeyAvailable => TargetTerminal.KeyAvailable;

  public event ConsoleCancelEventHandler? CancelKeyPress
  {
    add => TargetTerminal.CancelKeyPress += value;
    remove => TargetTerminal.CancelKeyPress -= value;
  }

  public ITerminal Write(string message)
  {
    TargetTerminal.Write(message);
    return this;
  }

  public ITerminal WriteLine(string? message = null)
  {
    TargetTerminal.WriteLine(message);
    return this;
  }

  public ITerminal WriteErrorLine(string? message = null)
  {
    TargetTerminal.WriteErrorLine(message);
    return this;
  }

  IConsole IConsole.Write(string message) => Write(message);

  IConsole IConsole.WriteLine(string? message) => WriteLine(message);

  IConsole IConsole.WriteErrorLine(string? message) => WriteErrorLine(message);

  public Task WriteLineAsync(string? message = null) => TargetTerminal.WriteLineAsync(message);

  public Task WriteErrorLineAsync(string? message = null) => TargetTerminal.WriteErrorLineAsync(message);

  public string? ReadLine() => TargetTerminal.ReadLine();

  public int Read() => TargetTerminal.Read();

  public ConsoleKeyInfo ReadKey() => TargetTerminal.ReadKey();

  public ConsoleKeyInfo ReadKey(bool intercept) => TargetTerminal.ReadKey(intercept);

  public Stream OpenStandardInput() => TargetTerminal.OpenStandardInput();

  public Stream OpenStandardOutput() => TargetTerminal.OpenStandardOutput();

  public Stream OpenStandardError() => TargetTerminal.OpenStandardError();

  public void SetIn(TextReader reader) => TargetTerminal.SetIn(reader);

  public void SetOut(TextWriter writer) => TargetTerminal.SetOut(writer);

  public void SetError(TextWriter writer) => TargetTerminal.SetError(writer);

  public void SetCursorPosition(int left, int top) => TargetTerminal.SetCursorPosition(left, top);

  public (int Left, int Top) GetCursorPosition() => TargetTerminal.GetCursorPosition();

  public void ResetColor() => TargetTerminal.ResetColor();

  public void Clear() => TargetTerminal.Clear();

  public void Beep() => TargetTerminal.Beep();

  public void Beep(int frequency, int duration) => TargetTerminal.Beep(frequency, duration);
}
