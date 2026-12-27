#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the REPL line-mode fallback when stdin is redirected (kanban 493).
#endregion

#region Design
// EOF must not reset the exit code: when the last executed line fails, the code stays non-zero after EOF.
// A terminal that is not flagged redirected but whose ReadKey throws (like a console-less host) must not
// make the REPL throw.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.RedirectedInput
{
  [TestTag("REPL")]
  public class RedirectedInputTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<RedirectedInputTests>();

    public static async Task Should_execute_piped_lines_then_exit_at_eof()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet x\nstatus\n", inputRedirected: true);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .Map("status")
          .WithHandler(() => "all-good")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      int exitCode = await nuruApp.RunAsync(["--interactive"]);

      keyReadFailingTerminal.OutputContains("Hello, x!").ShouldBeTrue("First piped command should run");
      keyReadFailingTerminal.OutputContains("all-good").ShouldBeTrue("Second piped command should run");
      exitCode.ShouldBe(0);
    }

    public static async Task Should_keep_processing_piped_commands_after_invalid_key_binding_config()
    {
      string configFile = Path.GetTempFileName();
      string? previous = Environment.GetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName);
      try
      {
        await File.WriteAllTextAsync(configFile, "{");
        Environment.SetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName, configFile);
        using KeyReadFailingTerminal keyReadFailingTerminal = new
        (
          "key-bindings\nkey-bindings --nope\nkey-bindings --profile Default\nexit\n",
          inputRedirected: true
        );

        NuruApp nuruApp = NuruApp.CreateBuilder()
          .UseTerminal(keyReadFailingTerminal)
          .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
          .Build();

        int exitCode = await nuruApp.RunAsync(["--interactive"]);

        keyReadFailingTerminal.ErrorContains($"Key binding config '{configFile}'").ShouldBeTrue();
        keyReadFailingTerminal.ErrorContains("Usage: key-bindings").ShouldBeTrue();
        keyReadFailingTerminal.OutputContains("Profile: Default").ShouldBeTrue();
        keyReadFailingTerminal.OutputContains("Goodbye!").ShouldBeTrue();
        exitCode.ShouldBe(0);
      }
      finally
      {
        Environment.SetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName, previous);
        File.Delete(configFile);
      }
    }

    public static async Task Should_run_exit_command_from_piped_input()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet y\nexit\n", inputRedirected: true);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      int exitCode = await nuruApp.RunAsync(["--interactive"]);

      keyReadFailingTerminal.OutputContains("Hello, y!").ShouldBeTrue("Piped command should run");
      keyReadFailingTerminal.OutputContains("Goodbye!").ShouldBeTrue("exit should end the session with the goodbye message");
      exitCode.ShouldBe(0);
    }

    public static async Task Should_keep_last_command_exit_code_when_eof_follows_a_failure()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet z\nnope\n", inputRedirected: true);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      int exitCode = await nuruApp.RunAsync(["--interactive"]);

      keyReadFailingTerminal.OutputContains("Hello, z!").ShouldBeTrue("First piped command should run");
      exitCode.ShouldNotBe(0, "A failing last command must surface as the process exit code even when EOF follows it");
    }

    public static async Task Should_not_throw_when_arrow_history_disabled_and_redirected()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet z\nexit\n", inputRedirected: true);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = false)
        .Build();

      int exitCode = await nuruApp.RunAsync(["--interactive"]);

      keyReadFailingTerminal.OutputContains("Hello, z!").ShouldBeTrue("Piped command should run");
      exitCode.ShouldBe(0);
    }
    public static async Task Should_report_one_stderr_line_when_console_input_is_unusable()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet w\n", inputRedirected: false);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      int exitCode = await nuruApp.RunAsync(["--interactive"]);

      keyReadFailingTerminal.ErrorContains("interactive input is unavailable")
        .ShouldBeTrue("Unusable console should produce one stderr line instead of an exception");
      keyReadFailingTerminal.OutputContains("Hello, w!").ShouldBeFalse("No command should run");
      exitCode.ShouldBe(1);
    }

    public static async Task Should_return_one_from_run_repl_async_when_console_input_is_unusable()
    {
      using KeyReadFailingTerminal keyReadFailingTerminal = new("greet w\n", inputRedirected: false);

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(keyReadFailingTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions => replOptions.EnableArrowHistory = true)
        .Build();

      int exitCode = await nuruApp.RunReplAsync();

      exitCode.ShouldBe(1);
    }
  }

  internal sealed class KeyReadFailingTerminal : ITerminal, IDisposable
  {
    private readonly TestTerminal InnerTestTerminal;
    private readonly bool InputRedirected;

    public KeyReadFailingTerminal(string input, bool inputRedirected)
    {
      InnerTestTerminal = new TestTerminal(input);
      InputRedirected = inputRedirected;
    }

    public bool OutputContains(string text) => InnerTestTerminal.OutputContains(text);
    public bool ErrorContains(string text) => InnerTestTerminal.ErrorContains(text);
    public void Dispose() => InnerTestTerminal.Dispose();

    public ConsoleKeyInfo ReadKey() => throw new InvalidOperationException("Cannot read keys when console input has been redirected.");
    public ConsoleKeyInfo ReadKey(bool intercept) => ReadKey();
    public bool IsInputRedirected => InputRedirected;

    public int CursorLeft { get => InnerTestTerminal.CursorLeft; set => InnerTestTerminal.CursorLeft = value; }
    public int CursorTop { get => InnerTestTerminal.CursorTop; set => InnerTestTerminal.CursorTop = value; }
    public bool CursorVisible { get => InnerTestTerminal.CursorVisible; set => InnerTestTerminal.CursorVisible = value; }
    public int WindowWidth => InnerTestTerminal.WindowWidth;
    public int WindowHeight => InnerTestTerminal.WindowHeight;
    public int BufferWidth => InnerTestTerminal.BufferWidth;
    public int BufferHeight => InnerTestTerminal.BufferHeight;
    public bool IsInteractive => InnerTestTerminal.IsInteractive;
    public bool SupportsColor => InnerTestTerminal.SupportsColor;
    public bool SupportsHyperlinks => InnerTestTerminal.SupportsHyperlinks;
    public ConsoleColor ForegroundColor { get => InnerTestTerminal.ForegroundColor; set => InnerTestTerminal.ForegroundColor = value; }
    public ConsoleColor BackgroundColor { get => InnerTestTerminal.BackgroundColor; set => InnerTestTerminal.BackgroundColor = value; }
    public bool TreatControlCAsInput { get => InnerTestTerminal.TreatControlCAsInput; set => InnerTestTerminal.TreatControlCAsInput = value; }
    public string Title { get => InnerTestTerminal.Title; set => InnerTestTerminal.Title = value; }
    public bool KeyAvailable => InnerTestTerminal.KeyAvailable;
    public event ConsoleCancelEventHandler? CancelKeyPress { add => InnerTestTerminal.CancelKeyPress += value; remove => InnerTestTerminal.CancelKeyPress -= value; }
    public System.Text.Encoding InputEncoding { get => InnerTestTerminal.InputEncoding; set => InnerTestTerminal.InputEncoding = value; }
    public System.Text.Encoding OutputEncoding { get => InnerTestTerminal.OutputEncoding; set => InnerTestTerminal.OutputEncoding = value; }
    public bool IsOutputRedirected => InnerTestTerminal.IsOutputRedirected;
    public bool IsErrorRedirected => InnerTestTerminal.IsErrorRedirected;
    public TextReader In => InnerTestTerminal.In;
    public TextWriter Out => InnerTestTerminal.Out;
    public TextWriter Error => InnerTestTerminal.Error;

    public ITerminal Write(string message) { InnerTestTerminal.Write(message); return this; }
    public ITerminal WriteLine(string? message = null) { InnerTestTerminal.WriteLine(message); return this; }
    public ITerminal WriteErrorLine(string? message = null) { InnerTestTerminal.WriteErrorLine(message); return this; }
    IConsole IConsole.Write(string message) => Write(message);
    IConsole IConsole.WriteLine(string? message) => WriteLine(message);
    IConsole IConsole.WriteErrorLine(string? message) => WriteErrorLine(message);
    public Task WriteLineAsync(string? message = null) => InnerTestTerminal.WriteLineAsync(message);
    public Task WriteErrorLineAsync(string? message = null) => InnerTestTerminal.WriteErrorLineAsync(message);
    public string? ReadLine() => InnerTestTerminal.ReadLine();
    public int Read() => InnerTestTerminal.Read();
    public Stream OpenStandardInput() => InnerTestTerminal.OpenStandardInput();
    public Stream OpenStandardOutput() => InnerTestTerminal.OpenStandardOutput();
    public Stream OpenStandardError() => InnerTestTerminal.OpenStandardError();
    public void SetIn(TextReader reader) => InnerTestTerminal.SetIn(reader);
    public void SetOut(TextWriter writer) => InnerTestTerminal.SetOut(writer);
    public void SetError(TextWriter writer) => InnerTestTerminal.SetError(writer);
    public void SetCursorPosition(int left, int top) => InnerTestTerminal.SetCursorPosition(left, top);
    public (int Left, int Top) GetCursorPosition() => InnerTestTerminal.GetCursorPosition();
    public void ResetColor() => InnerTestTerminal.ResetColor();
    public void Clear() => InnerTestTerminal.Clear();
    public void Beep() => InnerTestTerminal.Beep();
    public void Beep(int frequency, int duration) => InnerTestTerminal.Beep(frequency, duration);
  }
}
