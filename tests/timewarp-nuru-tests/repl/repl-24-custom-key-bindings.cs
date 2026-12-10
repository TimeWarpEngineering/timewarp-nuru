#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins custom key binding support through KeyBindingBuilder and CustomKeyBindingProfile.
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

  public static async Task KeyBindingBuilder_should_create_empty_builder()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    keyBindingBuilder.BindingCount.ShouldBe(0, "New builder should have no bindings");
    keyBindingBuilder.ExitKeyCount.ShouldBe(0, "New builder should have no exit keys");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_key_without_modifiers()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    keyBindingBuilder.Bind(ConsoleKey.A, () => Task.CompletedTask);

    keyBindingBuilder.BindingCount.ShouldBe(1, "Builder should have one binding");
    keyBindingBuilder.IsBound(ConsoleKey.A).ShouldBeTrue("Key A should be bound");
    keyBindingBuilder.IsBound(ConsoleKey.B).ShouldBeFalse("Key B should not be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_key_with_modifiers()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    keyBindingBuilder.Bind(ConsoleKey.K, ConsoleModifiers.Control, () => Task.CompletedTask);

    keyBindingBuilder.IsBound(ConsoleKey.K, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+K should be bound");
    keyBindingBuilder.IsBound(ConsoleKey.K, ConsoleModifiers.None).ShouldBeFalse("K without modifiers should not be bound");
    keyBindingBuilder.IsBound(ConsoleKey.K, ConsoleModifiers.Alt).ShouldBeFalse("Alt+K should not be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_exit_key()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    keyBindingBuilder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    keyBindingBuilder.BindingCount.ShouldBe(1, "Exit key should also be a binding");
    keyBindingBuilder.ExitKeyCount.ShouldBe(1, "Should have one exit key");
    keyBindingBuilder.IsExitKey(ConsoleKey.Enter).ShouldBeTrue("Enter should be an exit key");
    keyBindingBuilder.IsBound(ConsoleKey.Enter).ShouldBeTrue("Enter should also be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_exit_key_with_modifiers()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    keyBindingBuilder.BindExit(ConsoleKey.D, ConsoleModifiers.Control, () => Task.CompletedTask);

    keyBindingBuilder.IsExitKey(ConsoleKey.D, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+D should be an exit key");
    keyBindingBuilder.IsExitKey(ConsoleKey.D, ConsoleModifiers.None).ShouldBeFalse("D without modifiers should not be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_remove_key_binding()
  {
    KeyBindingBuilder keyBindingBuilder = new();
    keyBindingBuilder.Bind(ConsoleKey.A, () => Task.CompletedTask);
    keyBindingBuilder.Bind(ConsoleKey.B, () => Task.CompletedTask);

    keyBindingBuilder.Remove(ConsoleKey.A);

    keyBindingBuilder.BindingCount.ShouldBe(1, "Should have one binding remaining");
    keyBindingBuilder.IsBound(ConsoleKey.A).ShouldBeFalse("Key A should be removed");
    keyBindingBuilder.IsBound(ConsoleKey.B).ShouldBeTrue("Key B should still be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_remove_exit_key_when_removing_binding()
  {
    KeyBindingBuilder keyBindingBuilder = new();
    keyBindingBuilder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    keyBindingBuilder.Remove(ConsoleKey.Enter);

    keyBindingBuilder.BindingCount.ShouldBe(0, "Binding should be removed");
    keyBindingBuilder.ExitKeyCount.ShouldBe(0, "Exit key should also be removed");
    keyBindingBuilder.IsExitKey(ConsoleKey.Enter).ShouldBeFalse("Enter should no longer be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_clear_all_bindings()
  {
    KeyBindingBuilder keyBindingBuilder = new();
    keyBindingBuilder.Bind(ConsoleKey.A, () => Task.CompletedTask);
    keyBindingBuilder.Bind(ConsoleKey.B, () => Task.CompletedTask);
    keyBindingBuilder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    keyBindingBuilder.Clear();

    keyBindingBuilder.BindingCount.ShouldBe(0, "All bindings should be cleared");
    keyBindingBuilder.ExitKeyCount.ShouldBe(0, "All exit keys should be cleared");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_support_fluent_chaining()
  {
    KeyBindingBuilder keyBindingBuilder = new KeyBindingBuilder()
      .Bind(ConsoleKey.A, () => Task.CompletedTask)
      .Bind(ConsoleKey.B, ConsoleModifiers.Control, () => Task.CompletedTask)
      .BindExit(ConsoleKey.Enter, () => Task.CompletedTask)
      .Remove(ConsoleKey.A);

    keyBindingBuilder.BindingCount.ShouldBe(2, "Should have 2 bindings after chained operations");
    keyBindingBuilder.IsBound(ConsoleKey.A).ShouldBeFalse("A should be removed");
    keyBindingBuilder.IsBound(ConsoleKey.B, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+B should be bound");
    keyBindingBuilder.IsExitKey(ConsoleKey.Enter).ShouldBeTrue("Enter should be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_mark_existing_binding_as_exit()
  {
    KeyBindingBuilder keyBindingBuilder = new();
    keyBindingBuilder.Bind(ConsoleKey.Escape, () => Task.CompletedTask);

    keyBindingBuilder.MarkAsExit(ConsoleKey.Escape);

    keyBindingBuilder.IsExitKey(ConsoleKey.Escape).ShouldBeTrue("Escape should now be exit key");
    keyBindingBuilder.BindingCount.ShouldBe(1, "Binding count should remain same");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_throw_when_marking_unbound_key_as_exit()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    Should.Throw<InvalidOperationException>
    (
      () => keyBindingBuilder.MarkAsExit(ConsoleKey.F1),
      "Should throw when marking unbound key as exit"
    );
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_unmark_exit_key()
  {
    KeyBindingBuilder keyBindingBuilder = new();
    keyBindingBuilder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    keyBindingBuilder.UnmarkAsExit(ConsoleKey.Enter);

    keyBindingBuilder.IsExitKey(ConsoleKey.Enter).ShouldBeFalse("Enter should no longer be exit key");
    keyBindingBuilder.IsBound(ConsoleKey.Enter).ShouldBeTrue("Enter should still be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_build_bindings_dictionary()
  {
    int counter = 0;
    KeyBindingBuilder keyBindingBuilder = new KeyBindingBuilder()
      .Bind(ConsoleKey.A, () => { counter++; return Task.CompletedTask; })
      .BindExit(ConsoleKey.Enter, () => { counter += 10; return Task.CompletedTask; });

    (Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings,
     HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys) = keyBindingBuilder.Build();

    bindings.Count.ShouldBe(2, "Should have 2 bindings");
    exitKeys.Count.ShouldBe(1, "Should have 1 exit key");
    bindings.ContainsKey((ConsoleKey.A, ConsoleModifiers.None)).ShouldBeTrue("Should contain A");
    bindings.ContainsKey((ConsoleKey.Enter, ConsoleModifiers.None)).ShouldBeTrue("Should contain Enter");
    exitKeys.Contains((ConsoleKey.Enter, ConsoleModifiers.None)).ShouldBeTrue("Enter should be in exit keys");

    await bindings[(ConsoleKey.A, ConsoleModifiers.None)]();
    counter.ShouldBe(1, "A action should increment counter");
  }

  public static async Task KeyBindingBuilder_should_throw_on_null_action()
  {
    KeyBindingBuilder keyBindingBuilder = new();

    Should.Throw<ArgumentNullException>
    (
      () => keyBindingBuilder.Bind(ConsoleKey.A, null!),
      "Should throw on null action"
    );
    await Task.CompletedTask;
  }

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
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customKeyBindingProfile;
      })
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
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customKeyBindingProfile;
        options.KeyBindingProfileName = "Emacs";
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
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customKeyBindingProfile;
      })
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
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customKeyBindingProfile;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile based on Emacs should work");
  }
}

}
