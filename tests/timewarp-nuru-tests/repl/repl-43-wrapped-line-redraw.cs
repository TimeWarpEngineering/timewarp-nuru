#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins wrap-aware single-line redraw and cursor mapping in the REPL (task 454-019, M17).
#endregion

#region Design
// Cursor math on wrapped lines counts the prompt width: a prompt of 2 plus 25 chars is visual position 27 on
// width 20, so column 7 on row offset 1. An exact multiple of the width lands at column 0 of the next row,
// which the old code skipped.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.WrappedLineRedraw
{

[TestTag("REPL")]
public class WrappedLineRedrawTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WrappedLineRedrawTests>();

  private sealed class EmptyRouteProvider : IShellCompletionProvider
  {
    public IEnumerable<CompletionCandidate> GetCompletions(int cursorIndex, string[] words) => [];
    public bool IsKnownCommand(string token) => false;
  }

  private sealed class PrefixSRouteProvider : IShellCompletionProvider
  {
    public IEnumerable<CompletionCandidate> GetCompletions(int cursorIndex, string[] words)
    {
      string prefix = cursorIndex >= words.Length ? string.Empty : words[cursorIndex];
      if (!prefix.StartsWith('s'))
        yield break;

      yield return new CompletionCandidate("status", null, CompletionType.Command);
      yield return new CompletionCandidate("start", null, CompletionType.Command);
    }

    public bool IsKnownCommand(string token) =>
      token.Equals("status", StringComparison.OrdinalIgnoreCase) ||
      token.Equals("start", StringComparison.OrdinalIgnoreCase);
  }

  private static ReplConsoleReader CreateReader(TestTerminal testTerminal, IShellCompletionProvider? routeProviderShellCompletionProvider = null)
  {
    ReplOptions optionsReplOptions = new()
    {
      Prompt = "> ",
      EnableColors = false,
      PersistHistory = false
    };

    return new(
      history: [],
      shellCompletionProvider: routeProviderShellCompletionProvider ?? new EmptyRouteProvider(),
      replOptions: optionsReplOptions,
      loggerFactory: null,
      terminal: testTerminal);
  }

  public static async Task Queued_text_redraws_once_before_each_bound_key()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys(new string('a', 2000));
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKeys("bc");
    testTerminal.QueueKey(ConsoleKey.Enter);

    string? line = await CreateReader(testTerminal).ReadLineAsync("> ");
    line.ShouldBe(new string('a', 1999) + "bca");
    testTerminal.Output.Split("> ").Length.ShouldBe(4);
  }

  public static async Task Bottom_row_typing_scrolls_one_copy_and_enter_preserves_it_after_home()
  {
    using ScrollingTerminal scrollingTerminal = new();
    scrollingTerminal.InnerTestTerminal.QueueKeys("abcdefghijklmnopq");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Home);
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = scrollingTerminal.CreateReader([]);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("abcdefghijklmnopq");
    scrollingTerminal.Screen.ShouldBe("|> abcdef|ghijklmn|opq|");
    scrollingTerminal.CursorBeforeEnter.ShouldBe((2, 2));
  }

  public static async Task Growing_the_window_between_keys_preserves_prior_output_and_one_copy_of_input()
  {
    using ScrollingTerminal scrollingTerminal = new() { GrowBeforeKey = 3 };
    scrollingTerminal.SetCursorPosition(0, 1);
    scrollingTerminal.Write("old");
    scrollingTerminal.SetCursorPosition(0, 4);
    scrollingTerminal.InnerTestTerminal.QueueKeys("abcd");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);

    (await scrollingTerminal.CreateReader([]).ReadLineAsync("> ")).ShouldBe("abcd");
    scrollingTerminal.Screen.ShouldBe("|||old|||> abcd|");
  }

  public static async Task Deferred_wrap_at_bottom_margin_advances_once_at_exact_width()
  {
    using ScrollingTerminal scrollingTerminal = new() { DeferWrap = true };
    scrollingTerminal.InnerTestTerminal.QueueKeys("abcdef");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);

    (await scrollingTerminal.CreateReader([]).ReadLineAsync("> ")).ShouldBe("abcdef");
    scrollingTerminal.CursorBeforeEnter.ShouldBe((0, 4));
    scrollingTerminal.Screen.ShouldBe("||> abcdef||");
  }

  public static async Task Input_taller_than_window_keeps_the_visible_tail_aligned()
  {
    using ScrollingTerminal scrollingTerminal = new();
    const string Input = "abcdef1111111122222222333333334444444455";
    scrollingTerminal.InnerTestTerminal.QueueKeys(Input);
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);

    (await scrollingTerminal.CreateReader([]).ReadLineAsync("> ")).ShouldBe(Input);
    scrollingTerminal.CursorBeforeEnter.ShouldBe((2, 4));
    scrollingTerminal.Screen.ShouldBe("22222222|33333333|44444444|55|");
  }

  public static async Task Wrapped_search_cancellation_restores_multiline_input()
  {
    using ScrollingTerminal scrollingTerminal = new();
    scrollingTerminal.InnerTestTerminal.QueueKeys("abcdefg");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    scrollingTerminal.InnerTestTerminal.QueueKeys("xy");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.R, ctrl: true);
    scrollingTerminal.InnerTestTerminal.QueueKeys("z");
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Escape);
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);
    ReplConsoleReader replConsoleReader = scrollingTerminal.CreateReader(["zoom"]);

    (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("abcdefg\nxy");
    scrollingTerminal.Screen.ShouldBe("|> abcdef|g|>> xy|");
  }

  public static async Task Cursor_at_end_of_wrapped_line_maps_beyond_the_first_row()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 25));
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 25));
    testTerminal.CursorLeft.ShouldBe(7);
    testTerminal.CursorTop.ShouldBe(1);
  }

  public static async Task Cursor_at_exact_window_width_is_positioned_not_skipped()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 18));
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 18));
    testTerminal.CursorLeft.ShouldBe(0);
    testTerminal.CursorTop.ShouldBe(1);
  }

  public static async Task Enter_after_home_advances_from_the_last_wrapped_row()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 25));
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 25));
    testTerminal.CursorLeft.ShouldBe(7);
    testTerminal.CursorTop.ShouldBe(1);
  }

  public static async Task End_after_home_on_wrapped_line_restores_end_coordinates()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 25));
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.End);
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 25));
    testTerminal.CursorLeft.ShouldBe(7);
    testTerminal.CursorTop.ShouldBe(1);
  }

  public static async Task Shrinking_below_window_width_moves_cursor_back_to_the_prompt_row()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 25));
    for (int i = 0; i < 10; i++)
      testTerminal.QueueKey(ConsoleKey.Backspace);

    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 15));
    testTerminal.CursorLeft.ShouldBe(17);
    testTerminal.CursorTop.ShouldBe(0);
  }

  public static async Task Escape_after_wrap_clears_input_and_parks_cursor_after_the_prompt()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 25));
    testTerminal.QueueKey(ConsoleKey.Escape);
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal);
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(string.Empty);
    testTerminal.CursorLeft.ShouldBe(2);
    testTerminal.CursorTop.ShouldBe(0);
  }

  public static async Task Narrow_window_long_input_then_backspace_still_executes_shortened_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys("echo " + new string('x', 30));
    for (int i = 0; i < 26; i++)
      testTerminal.QueueKey(ConsoleKey.Backspace);

    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("echo {text}")
        .WithHandler((string text) => $"ECHO:{text}")
        .AsCommand()
        .Done()
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.Prompt = "> ";
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("ECHO:xxxx").ShouldBeTrue("shortened wrapped input must still execute");
  }

  private sealed class DeployProvider : IShellCompletionProvider
  {
    public IEnumerable<CompletionCandidate> GetCompletions(int cursorIndex, string[] words) => [];

    public bool TryGetParameterInfo(int cursorIndex, string[] words, out string? parameterName, out Type? parameterType)
    {
      parameterName = "env";
      parameterType = typeof(string);
      return true;
    }
  }

  private sealed class UnavailableSource : ICompletionSource
  {
    public IEnumerable<CompletionCandidate> GetCompletions(CompletionContext completionContext) =>
      throw new InvalidOperationException("offline");
  }

  public static Task Tab_redraws_wrapped_input_below_completion_error() =>
    AssertCompletionErrorRedraw(ConsoleKey.Tab, alt: false);

  public static Task Alt_equals_redraws_wrapped_input_below_completion_error() =>
    AssertCompletionErrorRedraw(ConsoleKey.OemPlus, alt: true);

  private static async Task AssertCompletionErrorRedraw(ConsoleKey consoleKey, bool alt)
  {
    using ScrollingTerminal scrollingTerminal = new(windowWidth: 20);
    const string Input = "deploy production-east";
    scrollingTerminal.InnerTestTerminal.QueueKeys(Input);
    scrollingTerminal.InnerTestTerminal.QueueKey(consoleKey, alt: alt);
    scrollingTerminal.InnerTestTerminal.QueueKey(ConsoleKey.Enter);

    CompletionSourceRegistry completionSourceRegistry = new();
    completionSourceRegistry.RegisterForParameter("env", new UnavailableSource());
    ReplOptions replOptions = new()
    {
      EnableColors = false,
      KeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
        .Add(ConsoleKey.OemPlus, ConsoleModifiers.Alt, static replConsoleReader => replConsoleReader.HandlePossibleCompletionsAsync)
    };
    ReplConsoleReader replConsoleReader = new([], new DeployProvider(), replOptions, null, scrollingTerminal, completionSourceRegistry);

    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(Input);
    scrollingTerminal.Screen.ShouldBe("Completion failed: o|ffline|> deploy production-|east|");
  }

  public static async Task Enter_after_alt_equals_and_home_on_wrapped_line_uses_last_row()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 20;
    testTerminal.QueueKeys(new string('a', 23) + " s");
    testTerminal.QueueKey(ConsoleKey.Oem7, alt: true);
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal, new PrefixSRouteProvider());
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe(new string('a', 23) + " s");
    testTerminal.OutputContains("Available completions").ShouldBeTrue();
    testTerminal.CursorLeft.ShouldBe(7);
  }

  public static async Task Home_after_alt_equals_on_non_wrapped_line_parks_at_prompt_column()
  {
    using TestTerminal testTerminal = new();
    testTerminal.WindowWidth = 80;
    testTerminal.QueueKeys("s");
    testTerminal.QueueKey(ConsoleKey.Oem7, alt: true);
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKey(ConsoleKey.Enter);

    ReplConsoleReader replConsoleReader = CreateReader(testTerminal, new PrefixSRouteProvider());
    string? line = await replConsoleReader.ReadLineAsync("> ");

    line.ShouldBe("s");
    testTerminal.OutputContains("Available completions").ShouldBeTrue();
    testTerminal.CursorLeft.ShouldBe(2);
  }
}

  internal sealed class ScrollingTerminal : ITerminal, IDisposable
  {
    public TestTerminal InnerTestTerminal { get; } = new();
    private char[][] Rows;
    private int KeysRead;
    private bool WrapPending;
    public int GrowBeforeKey { get; init; }
    public bool DeferWrap { get; init; }
    public string Screen => string.Join("|", Rows.Select(row => new string(row).TrimEnd()));
    public (int Left, int Top) CursorBeforeEnter { get; private set; }

    public ScrollingTerminal(int windowWidth = 8)
    {
      WindowWidth = windowWidth;
      Rows = [.. Enumerable.Range(0, 5).Select(_ => new string(' ', WindowWidth).ToCharArray())];
      SetCursorPosition(0, WindowHeight - 1);
    }

    public ReplConsoleReader CreateReader(string[] history) =>
      new(history, null!, new ReplOptions { Prompt = "> ", EnableColors = false, ContinuationPrompt = ">> " }, null, this);

    public void Dispose() => InnerTestTerminal.Dispose();
    public ConsoleKeyInfo ReadKey() => ReadKey(true);
    public ConsoleKeyInfo ReadKey(bool intercept)
    {
      if (++KeysRead == GrowBeforeKey)
      {
        Rows = [.. Enumerable.Range(0, 3).Select(_ => new string(' ', WindowWidth).ToCharArray()), .. Rows];
        CursorTop += 3;
      }

      ConsoleKeyInfo consoleKeyInfo = InnerTestTerminal.ReadKey(intercept);
      if (consoleKeyInfo.Key == ConsoleKey.Enter) CursorBeforeEnter = GetCursorPosition();
      return consoleKeyInfo;
    }

    public ITerminal Write(string message)
    {
      foreach (char value in message)
      {
        if (WrapPending) WriteLine();
        Rows[CursorTop][CursorLeft] = value;
        if (CursorLeft < WindowWidth - 1)
          CursorLeft++;
        else if (DeferWrap)
          WrapPending = true;
        else
          WriteLine();
      }

      return this;
    }

    public ITerminal WriteLine(string? message = null)
    {
      if (message is not null) Write(message);
      WrapPending = false;
      CursorLeft = 0;
      if (CursorTop < WindowHeight - 1)
      {
        CursorTop++;
      }
      else
      {
        Array.Copy(Rows, 1, Rows, 0, Rows.Length - 1);
        Rows[^1] = new string(' ', WindowWidth).ToCharArray();
      }

      return this;
    }

    public Task WriteLineAsync(string? message = null)
    {
      WriteLine(message);
      return Task.CompletedTask;
    }

    public bool IsInputRedirected => false;
    public int CursorLeft { get => InnerTestTerminal.CursorLeft; set => InnerTestTerminal.CursorLeft = value; }
    public int CursorTop { get => InnerTestTerminal.CursorTop; set => InnerTestTerminal.CursorTop = value; }
    public bool CursorVisible { get => InnerTestTerminal.CursorVisible; set => InnerTestTerminal.CursorVisible = value; }
    public int WindowWidth { get; }
    public int WindowHeight => Rows.Length;
    public int BufferWidth => WindowWidth;
    public int BufferHeight => WindowHeight;
    public bool IsInteractive => InnerTestTerminal.IsInteractive;
    public bool SupportsColor => InnerTestTerminal.SupportsColor;
    public bool SupportsHyperlinks => InnerTestTerminal.SupportsHyperlinks;
    public ConsoleColor ForegroundColor { get => InnerTestTerminal.ForegroundColor; set => InnerTestTerminal.ForegroundColor = value; }
    public ConsoleColor BackgroundColor { get => InnerTestTerminal.BackgroundColor; set => InnerTestTerminal.BackgroundColor = value; }
    public bool TreatControlCAsInput { get => InnerTestTerminal.TreatControlCAsInput; set => InnerTestTerminal.TreatControlCAsInput = value; }
    public string Title { get => InnerTestTerminal.Title; set => InnerTestTerminal.Title = value; }
    public bool KeyAvailable => false;
    public event ConsoleCancelEventHandler? CancelKeyPress { add => InnerTestTerminal.CancelKeyPress += value; remove => InnerTestTerminal.CancelKeyPress -= value; }
    public System.Text.Encoding InputEncoding { get => InnerTestTerminal.InputEncoding; set => InnerTestTerminal.InputEncoding = value; }
    public System.Text.Encoding OutputEncoding { get => InnerTestTerminal.OutputEncoding; set => InnerTestTerminal.OutputEncoding = value; }
    public bool IsOutputRedirected => InnerTestTerminal.IsOutputRedirected;
    public bool IsErrorRedirected => InnerTestTerminal.IsErrorRedirected;
    public TextReader In => InnerTestTerminal.In;
    public TextWriter Out => InnerTestTerminal.Out;
    public TextWriter Error => InnerTestTerminal.Error;

    public ITerminal WriteErrorLine(string? message = null) => WriteLine(message);
    IConsole IConsole.Write(string message) => Write(message);
    IConsole IConsole.WriteLine(string? message) => WriteLine(message);
    IConsole IConsole.WriteErrorLine(string? message) => WriteErrorLine(message);

    public Task WriteErrorLineAsync(string? message = null) => InnerTestTerminal.WriteErrorLineAsync(message);
    public string? ReadLine() => InnerTestTerminal.ReadLine();
    public int Read() => InnerTestTerminal.Read();
    public Stream OpenStandardInput() => InnerTestTerminal.OpenStandardInput();
    public Stream OpenStandardOutput() => InnerTestTerminal.OpenStandardOutput();
    public Stream OpenStandardError() => InnerTestTerminal.OpenStandardError();
    public void SetIn(TextReader reader) => InnerTestTerminal.SetIn(reader);
    public void SetOut(TextWriter writer) => InnerTestTerminal.SetOut(writer);
    public void SetError(TextWriter writer) => InnerTestTerminal.SetError(writer);
    public void SetCursorPosition(int left, int top)
    {
      ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(top, WindowHeight);
      ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(left, WindowWidth);
      WrapPending = false;
      InnerTestTerminal.SetCursorPosition(left, top);
    }
    public (int Left, int Top) GetCursorPosition() => InnerTestTerminal.GetCursorPosition();
    public void ResetColor() => InnerTestTerminal.ResetColor();
    public void Clear() => InnerTestTerminal.Clear();
    public void Beep() => InnerTestTerminal.Beep();
    public void Beep(int frequency, int duration) => InnerTestTerminal.Beep(frequency, duration);
  }
}
