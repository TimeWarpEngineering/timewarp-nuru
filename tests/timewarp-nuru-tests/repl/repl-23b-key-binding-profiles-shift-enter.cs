#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins Shift+Enter (AddLine) on all key binding profiles and profile factory/resolution by name; split from repl-23-key-binding-profiles.cs.
#endregion

#region Design
// Shift+Enter (AddLine) is checked on all profiles.
// Handler methods are internal rather than private so the source-generated interceptor can reference the
// method group.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.KeyBindingProfilesShiftEnter
{

[TestTag("REPL")]
public class KeyBindingProfileShiftEnterTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<KeyBindingProfileShiftEnterTests>();

  public static async Task Emacs_profile_should_support_shift_enter_add_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("line1 line2")
        .WithHandler(ShiftEnterEmacs)
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Emacs";
        options.EnableColors = false;
        options.WelcomeMessage = null;
        options.PersistHistory = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SHIFT-ENTER-Emacs")
      .ShouldBeTrue("Emacs profile must bind Shift+Enter to AddLine (not swallow the chord)");
  }

  public static async Task Vi_profile_should_support_shift_enter_add_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("line1 line2")
        .WithHandler(ShiftEnterVi)
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Vi";
        options.EnableColors = false;
        options.WelcomeMessage = null;
        options.PersistHistory = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SHIFT-ENTER-Vi")
      .ShouldBeTrue("Vi profile must bind Shift+Enter to AddLine (not swallow the chord)");
  }

  public static async Task VSCode_profile_should_support_shift_enter_add_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("line1 line2")
        .WithHandler(ShiftEnterVSCode)
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "VSCode";
        options.EnableColors = false;
        options.WelcomeMessage = null;
        options.PersistHistory = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SHIFT-ENTER-VSCode")
      .ShouldBeTrue("VSCode profile must bind Shift+Enter to AddLine (not swallow the chord)");
  }

  public static async Task Default_profile_should_support_shift_enter_add_line()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueKeys("line1");
    testTerminal.QueueKey(ConsoleKey.Enter, shift: true);
    testTerminal.QueueKeys("line2");
    testTerminal.QueueKey(ConsoleKey.Enter);
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("line1 line2")
        .WithHandler(ShiftEnterDefault)
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Default";
        options.EnableColors = false;
        options.WelcomeMessage = null;
        options.PersistHistory = false;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("SHIFT-ENTER-Default")
      .ShouldBeTrue("Default profile must bind Shift+Enter to AddLine (not swallow the chord)");
  }

  internal static string ShiftEnterEmacs() => "SHIFT-ENTER-Emacs";
  internal static string ShiftEnterVi() => "SHIFT-ENTER-Vi";
  internal static string ShiftEnterVSCode() => "SHIFT-ENTER-VSCode";
  internal static string ShiftEnterDefault() => "SHIFT-ENTER-Default";

  public static void Should_resolve_default_profile_by_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Default";
      })
      .Build();

    nuruApp.ShouldNotBeNull("App should build with Default profile");
  }

  public static void Should_resolve_emacs_profile_by_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Emacs";
      })
      .Build();

    nuruApp.ShouldNotBeNull("App should build with Emacs profile");
  }

  public static void Should_resolve_vi_profile_by_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "Vi";
      })
      .Build();

    nuruApp.ShouldNotBeNull("App should build with Vi profile");
  }

  public static void Should_resolve_vscode_profile_by_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfileName = "VSCode";
      })
      .Build();

    nuruApp.ShouldNotBeNull("App should build with VSCode profile");
  }

  public static void Should_throw_on_unknown_profile_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    Should.Throw<ArgumentException>(() =>
    {
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(options =>
        {
          options.KeyBindingProfileName = "InvalidProfile";
        })
        .Build();
    }, "Unknown profile name should throw ArgumentException");
  }

  public static void Should_default_to_default_profile_when_not_specified()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .Build();

    nuruApp.ShouldNotBeNull("App should build with implicit Default profile");
  }
}

}
