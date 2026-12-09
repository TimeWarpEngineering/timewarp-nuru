#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the built-in key binding profiles (Default, Emacs, Vi, VSCode) of the REPL.
#endregion

#region Design
// These tests focus on profile instantiation, resolution, and basic smoke tests. Detailed key binding tests
// are in repl-18-psreadline-keybindings.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.KeyBindingProfiles
{

[TestTag("REPL")]
public class KeyBindingProfileTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<KeyBindingProfileTests>();

  public static void Should_instantiate_default_profile()
  {
    DefaultKeyBindingProfile profile = new();

    profile.ShouldNotBeNull("Profile should be instantiated");
    profile.Name.ShouldBe("Default", "Profile name should be 'Default'");
  }

  public static void Should_instantiate_emacs_profile()
  {
    EmacsKeyBindingProfile profile = new();

    profile.ShouldNotBeNull("Profile should be instantiated");
    profile.Name.ShouldBe("Emacs", "Profile name should be 'Emacs'");
  }

  public static void Should_instantiate_vi_profile()
  {
    ViKeyBindingProfile profile = new();

    profile.ShouldNotBeNull("Profile should be instantiated");
    profile.Name.ShouldBe("Vi", "Profile name should be 'Vi'");
  }

  public static void Should_instantiate_vscode_profile()
  {
    VSCodeKeyBindingProfile profile = new();

    profile.ShouldNotBeNull("Profile should be instantiated");
    profile.Name.ShouldBe("VSCode", "Profile name should be 'VSCode'");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Default_profile_should_execute_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("help");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Default";
        options.WelcomeMessage = null;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Commands:")
      .ShouldBeTrue("Default profile should execute commands");
  }

  public static async Task Default_profile_should_support_ctrl_a_for_line_start()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("world");
    terminal.QueueKey(ConsoleKey.A, ctrl: true);
    terminal.QueueKeys("hello ");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Default";
        options.WelcomeMessage = null;
      })
      .Map("hello {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Hello, world!")
      .ShouldBeTrue("Ctrl+A should move cursor to beginning");
  }

  public static async Task Default_profile_should_support_arrow_keys()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Default";
        options.WelcomeMessage = null;
      })
      .Map("tet")
        .WithHandler(() => "Arrow keys work!")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Arrow keys work!")
      .ShouldBeTrue("Arrow keys should allow navigation");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Emacs_profile_should_execute_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("help");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Emacs";
        options.WelcomeMessage = null;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Commands:")
      .ShouldBeTrue("Emacs profile should execute commands");
  }

  public static async Task Emacs_profile_should_support_ctrl_f_and_ctrl_b()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("hello");
    terminal.QueueKey(ConsoleKey.B, ctrl: true);
    terminal.QueueKey(ConsoleKey.B, ctrl: true);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.F, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Emacs";
        options.WelcomeMessage = null;
      })
      .Map("helo")
        .WithHandler(() => "Emacs Ctrl+F/B work!")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Emacs Ctrl+F/B work!")
      .ShouldBeTrue("Emacs profile should support Ctrl+F and Ctrl+B");
  }

  public static async Task Emacs_profile_should_support_ctrl_p_for_history()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("version");
    terminal.QueueKey(ConsoleKey.P, ctrl: true);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Emacs";
        options.WelcomeMessage = null;
      })
      .Map("version")
        .WithHandler(() => "1.0.0")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("1.0.0")
      .ShouldBeTrue("Ctrl+P should recall previous command and execute it");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Vi_profile_should_execute_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("help");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Vi";
        options.WelcomeMessage = null;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Commands:")
      .ShouldBeTrue("Vi profile should execute commands");
  }

  public static async Task Vi_profile_should_support_arrow_keys()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("test");
    terminal.QueueKey(ConsoleKey.LeftArrow);
    terminal.QueueKey(ConsoleKey.Backspace);
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Vi";
        options.WelcomeMessage = null;
      })
      .Map("tet")
        .WithHandler(() => "Vi arrow keys work!")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Vi arrow keys work!")
      .ShouldBeTrue("Vi profile should support arrow keys");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task VSCode_profile_should_execute_commands()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("help");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "VSCode";
        options.WelcomeMessage = null;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Commands:")
      .ShouldBeTrue("VSCode profile should execute commands");
  }

  public static async Task VSCode_profile_should_support_home_and_end()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("middle");
    terminal.QueueKey(ConsoleKey.Home);
    terminal.QueueKeys("start-");
    terminal.QueueKey(ConsoleKey.End);
    terminal.QueueKeys("-end");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "VSCode";
        options.WelcomeMessage = null;
      })
      .Map("start-middle-end")
        .WithHandler(() => "VSCode Home/End work!")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("VSCode Home/End work!")
      .ShouldBeTrue("VSCode profile should support Home/End keys");
  }

  public static async Task VSCode_profile_should_support_ctrl_arrow_for_words()
  {
    using TestTerminal terminal = new();
    terminal.QueueKeys("one two");
    terminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    terminal.QueueKeys("X");
    terminal.QueueKey(ConsoleKey.Enter);
    terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "VSCode";
        options.WelcomeMessage = null;
      })
      .Map("one Xtwo")
        .WithHandler(() => "VSCode word movement works!")
        .AsQuery()
        .Done()
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("VSCode word movement works!")
      .ShouldBeTrue("VSCode profile should support Ctrl+Arrow for word movement");
  }
}

}
