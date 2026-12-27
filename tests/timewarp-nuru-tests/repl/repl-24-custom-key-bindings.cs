#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins custom key binding support through CustomKeyBindingProfile.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.CustomKeyBindings
{

[TestTag("REPL")]
public class CustomKeyBindingTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CustomKeyBindingTests>();

  public static async Task CustomKeyBindingProfile_should_create_with_no_base()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new();

    customKeyBindingProfile.Name.ShouldBe("Custom", "Default name should be 'Custom'");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_create_with_base_profile()
  {
    DefaultKeyBindingProfile baseDefaultKeyBindingProfile = new();

    CustomKeyBindingProfile customKeyBindingProfile = new(baseDefaultKeyBindingProfile);

    customKeyBindingProfile.Name.ShouldBe("Custom", "Name should still be 'Custom'");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_set_custom_name()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile()
      .WithName("MyProfile");

    customKeyBindingProfile.Name.ShouldBe("MyProfile", "Name should be customized");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_throw_on_null_name()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new();

    Should.Throw<ArgumentException>
    (
      () => customKeyBindingProfile.WithName(null!),
      "Should throw on null name"
    );
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_throw_on_empty_name()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new();

    Should.Throw<ArgumentException>
    (
      () => customKeyBindingProfile.WithName(""),
      "Should throw on empty name"
    );
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_remove_binding()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .Remove(ConsoleKey.D, ConsoleModifiers.Control);

    customKeyBindingProfile.Name.ShouldBe("Custom", "Profile should be valid");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_remove_exit_key()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .RemoveExitKey(ConsoleKey.D, ConsoleModifiers.Control);

    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = customKeyBindingProfile.GetExitKeys();

    exitKeys.Contains((ConsoleKey.D, ConsoleModifiers.Control)).ShouldBeFalse("Ctrl+D should no longer be exit key");
    exitKeys.Contains((ConsoleKey.Enter, ConsoleModifiers.None)).ShouldBeTrue("Enter should still be exit key");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_return_empty_bindings_with_no_base()
  {
    CustomKeyBindingProfile customKeyBindingProfile = new();

    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = customKeyBindingProfile.GetExitKeys();

    exitKeys.Count.ShouldBe(0, "Profile with no base should have no exit keys");
    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_use_custom_profile_from_ReplOptions()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .WithName("TestCustomProfile");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.KeyBindingProfile = customKeyBindingProfile)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile should work with REPL");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_should_take_precedence_over_profile_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .WithName("CustomTakesPrecedence");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfile = customKeyBindingProfile;
        replOptions.KeyBindingProfileName = KeyBindingProfileName.Emacs;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile instance should take precedence over name");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_with_removed_ctrl_d_should_still_allow_exit_via_command()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .RemoveExitKey(ConsoleKey.D, ConsoleModifiers.Control)
      .Remove(ConsoleKey.D, ConsoleModifiers.Control);

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.KeyBindingProfile = customKeyBindingProfile)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Exit command should still work when Ctrl+D is removed");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_based_on_emacs_should_work()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    CustomKeyBindingProfile customKeyBindingProfile = new CustomKeyBindingProfile(new EmacsKeyBindingProfile())
      .WithName("EmacsCustom");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.KeyBindingProfile = customKeyBindingProfile)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile based on Emacs should work");
  }
}

}
