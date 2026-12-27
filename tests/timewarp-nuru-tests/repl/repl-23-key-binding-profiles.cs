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
    DefaultKeyBindingProfile defaultKeyBindingProfile = new();

    defaultKeyBindingProfile.ShouldNotBeNull("Profile should be instantiated");
    defaultKeyBindingProfile.Name.ShouldBe("Default", "Profile name should be 'Default'");
  }

  public static void Should_instantiate_emacs_profile()
  {
    EmacsKeyBindingProfile emacsKeyBindingProfile = new();

    emacsKeyBindingProfile.ShouldNotBeNull("Profile should be instantiated");
    emacsKeyBindingProfile.Name.ShouldBe("Emacs", "Profile name should be 'Emacs'");
  }

  public static void Should_instantiate_vi_profile()
  {
    ViKeyBindingProfile viKeyBindingProfile = new();

    viKeyBindingProfile.ShouldNotBeNull("Profile should be instantiated");
    viKeyBindingProfile.Name.ShouldBe("Vi", "Profile name should be 'Vi'");
  }

  public static void Should_instantiate_vscode_profile()
  {
    VSCodeKeyBindingProfile vsCodeKeyBindingProfile = new();

    vsCodeKeyBindingProfile.ShouldNotBeNull("Profile should be instantiated");
    vsCodeKeyBindingProfile.Name.ShouldBe("VSCode", "Profile name should be 'VSCode'");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Default_profile_should_execute_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("help");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Default;
        replOptions.WelcomeMessage = null;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Commands:")
      .ShouldBeTrue("Default profile should execute commands");
  }

  public static async Task Default_profile_should_support_ctrl_a_for_line_start()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("world");
    testTerminal.QueueKey(ConsoleKey.A, ctrl: true);
    testTerminal.QueueKeys("hello ");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Default;
        replOptions.WelcomeMessage = null;
      })
      .Map("hello {name}")
        .WithHandler((string name) => $"Hello, {name}!")
        .AsCommand()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Hello, world!")
      .ShouldBeTrue("Ctrl+A should move cursor to beginning");
  }

  public static async Task Default_profile_should_support_arrow_keys()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Default;
        replOptions.WelcomeMessage = null;
      })
      .Map("tet")
        .WithHandler(() => "Arrow keys work!")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Arrow keys work!")
      .ShouldBeTrue("Arrow keys should allow navigation");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Emacs_profile_should_execute_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("help");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Emacs;
        replOptions.WelcomeMessage = null;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Commands:")
      .ShouldBeTrue("Emacs profile should execute commands");
  }

  public static async Task Emacs_profile_should_support_ctrl_f_and_ctrl_b()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("hello");
    testTerminal.QueueKey(ConsoleKey.B, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.B, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.F, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Emacs;
        replOptions.WelcomeMessage = null;
      })
      .Map("helo")
        .WithHandler(() => "Emacs Ctrl+F/B work!")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Emacs Ctrl+F/B work!")
      .ShouldBeTrue("Emacs profile should support Ctrl+F and Ctrl+B");
  }

  public static async Task Emacs_profile_should_support_ctrl_p_for_history()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("version");
    testTerminal.QueueKey(ConsoleKey.P, ctrl: true);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Emacs;
        replOptions.WelcomeMessage = null;
      })
      .Map("version")
        .WithHandler(() => "1.0.0")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("1.0.0")
      .ShouldBeTrue("Ctrl+P should recall previous command and execute it");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task Vi_profile_should_execute_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("help");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Vi;
        replOptions.WelcomeMessage = null;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Commands:")
      .ShouldBeTrue("Vi profile should execute commands");
  }

  public static async Task Vi_profile_should_support_arrow_keys()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("test");
    testTerminal.QueueKey(ConsoleKey.LeftArrow);
    testTerminal.QueueKey(ConsoleKey.Backspace);
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Vi;
        replOptions.WelcomeMessage = null;
      })
      .Map("tet")
        .WithHandler(() => "Vi arrow keys work!")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Vi arrow keys work!")
      .ShouldBeTrue("Vi profile should support arrow keys");
  }

  [Skip("Help output format not yet finalized - see task 069")]
  public static async Task VSCode_profile_should_execute_commands()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("help");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.VSCode;
        replOptions.WelcomeMessage = null;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Commands:")
      .ShouldBeTrue("VSCode profile should execute commands");
  }

  public static async Task VSCode_profile_should_support_home_and_end()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("middle");
    testTerminal.QueueKey(ConsoleKey.Home);
    testTerminal.QueueKeys("start-");
    testTerminal.QueueKey(ConsoleKey.End);
    testTerminal.QueueKeys("-end");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.VSCode;
        replOptions.WelcomeMessage = null;
      })
      .Map("start-middle-end")
        .WithHandler(() => "VSCode Home/End work!")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("VSCode Home/End work!")
      .ShouldBeTrue("VSCode profile should support Home/End keys");
  }

  public static async Task VSCode_profile_should_support_ctrl_arrow_for_words()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("one two");
    testTerminal.QueueKey(ConsoleKey.LeftArrow, ctrl: true);
    testTerminal.QueueKeys("X");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfileName = KeyBindingProfileName.VSCode;
        replOptions.WelcomeMessage = null;
      })
      .Map("one Xtwo")
        .WithHandler(() => "VSCode word movement works!")
        .AsQuery()
        .Done()
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("VSCode word movement works!")
      .ShouldBeTrue("VSCode profile should support Ctrl+Arrow for word movement");
  }
}

}
