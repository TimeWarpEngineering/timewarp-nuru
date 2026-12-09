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
    KeyBindingBuilder builder = new();

    builder.BindingCount.ShouldBe(0, "New builder should have no bindings");
    builder.ExitKeyCount.ShouldBe(0, "New builder should have no exit keys");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_key_without_modifiers()
  {
    KeyBindingBuilder builder = new();

    builder.Bind(ConsoleKey.A, () => Task.CompletedTask);

    builder.BindingCount.ShouldBe(1, "Builder should have one binding");
    builder.IsBound(ConsoleKey.A).ShouldBeTrue("Key A should be bound");
    builder.IsBound(ConsoleKey.B).ShouldBeFalse("Key B should not be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_key_with_modifiers()
  {
    KeyBindingBuilder builder = new();

    builder.Bind(ConsoleKey.K, ConsoleModifiers.Control, () => Task.CompletedTask);

    builder.IsBound(ConsoleKey.K, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+K should be bound");
    builder.IsBound(ConsoleKey.K, ConsoleModifiers.None).ShouldBeFalse("K without modifiers should not be bound");
    builder.IsBound(ConsoleKey.K, ConsoleModifiers.Alt).ShouldBeFalse("Alt+K should not be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_exit_key()
  {
    KeyBindingBuilder builder = new();

    builder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    builder.BindingCount.ShouldBe(1, "Exit key should also be a binding");
    builder.ExitKeyCount.ShouldBe(1, "Should have one exit key");
    builder.IsExitKey(ConsoleKey.Enter).ShouldBeTrue("Enter should be an exit key");
    builder.IsBound(ConsoleKey.Enter).ShouldBeTrue("Enter should also be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_bind_exit_key_with_modifiers()
  {
    KeyBindingBuilder builder = new();

    builder.BindExit(ConsoleKey.D, ConsoleModifiers.Control, () => Task.CompletedTask);

    builder.IsExitKey(ConsoleKey.D, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+D should be an exit key");
    builder.IsExitKey(ConsoleKey.D, ConsoleModifiers.None).ShouldBeFalse("D without modifiers should not be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_remove_key_binding()
  {
    KeyBindingBuilder builder = new();
    builder.Bind(ConsoleKey.A, () => Task.CompletedTask);
    builder.Bind(ConsoleKey.B, () => Task.CompletedTask);

    builder.Remove(ConsoleKey.A);

    builder.BindingCount.ShouldBe(1, "Should have one binding remaining");
    builder.IsBound(ConsoleKey.A).ShouldBeFalse("Key A should be removed");
    builder.IsBound(ConsoleKey.B).ShouldBeTrue("Key B should still be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_remove_exit_key_when_removing_binding()
  {
    KeyBindingBuilder builder = new();
    builder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    builder.Remove(ConsoleKey.Enter);

    builder.BindingCount.ShouldBe(0, "Binding should be removed");
    builder.ExitKeyCount.ShouldBe(0, "Exit key should also be removed");
    builder.IsExitKey(ConsoleKey.Enter).ShouldBeFalse("Enter should no longer be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_clear_all_bindings()
  {
    KeyBindingBuilder builder = new();
    builder.Bind(ConsoleKey.A, () => Task.CompletedTask);
    builder.Bind(ConsoleKey.B, () => Task.CompletedTask);
    builder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    builder.Clear();

    builder.BindingCount.ShouldBe(0, "All bindings should be cleared");
    builder.ExitKeyCount.ShouldBe(0, "All exit keys should be cleared");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_support_fluent_chaining()
  {
    KeyBindingBuilder builder = new KeyBindingBuilder()
      .Bind(ConsoleKey.A, () => Task.CompletedTask)
      .Bind(ConsoleKey.B, ConsoleModifiers.Control, () => Task.CompletedTask)
      .BindExit(ConsoleKey.Enter, () => Task.CompletedTask)
      .Remove(ConsoleKey.A);

    builder.BindingCount.ShouldBe(2, "Should have 2 bindings after chained operations");
    builder.IsBound(ConsoleKey.A).ShouldBeFalse("A should be removed");
    builder.IsBound(ConsoleKey.B, ConsoleModifiers.Control).ShouldBeTrue("Ctrl+B should be bound");
    builder.IsExitKey(ConsoleKey.Enter).ShouldBeTrue("Enter should be exit key");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_mark_existing_binding_as_exit()
  {
    KeyBindingBuilder builder = new();
    builder.Bind(ConsoleKey.Escape, () => Task.CompletedTask);

    builder.MarkAsExit(ConsoleKey.Escape);

    builder.IsExitKey(ConsoleKey.Escape).ShouldBeTrue("Escape should now be exit key");
    builder.BindingCount.ShouldBe(1, "Binding count should remain same");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_throw_when_marking_unbound_key_as_exit()
  {
    KeyBindingBuilder builder = new();

    Should.Throw<InvalidOperationException>
    (
      () => builder.MarkAsExit(ConsoleKey.F1),
      "Should throw when marking unbound key as exit"
    );
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_unmark_exit_key()
  {
    KeyBindingBuilder builder = new();
    builder.BindExit(ConsoleKey.Enter, () => Task.CompletedTask);

    builder.UnmarkAsExit(ConsoleKey.Enter);

    builder.IsExitKey(ConsoleKey.Enter).ShouldBeFalse("Enter should no longer be exit key");
    builder.IsBound(ConsoleKey.Enter).ShouldBeTrue("Enter should still be bound");
    await Task.CompletedTask;
  }

  public static async Task KeyBindingBuilder_should_build_bindings_dictionary()
  {
    int counter = 0;
    KeyBindingBuilder builder = new KeyBindingBuilder()
      .Bind(ConsoleKey.A, () => { counter++; return Task.CompletedTask; })
      .BindExit(ConsoleKey.Enter, () => { counter += 10; return Task.CompletedTask; });

    (Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings,
     HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys) = builder.Build();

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
    KeyBindingBuilder builder = new();

    Should.Throw<ArgumentNullException>
    (
      () => builder.Bind(ConsoleKey.A, null!),
      "Should throw on null action"
    );
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_create_with_no_base()
  {
    CustomKeyBindingProfile profile = new();

    profile.Name.ShouldBe("Custom", "Default name should be 'Custom'");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_create_with_base_profile()
  {
    DefaultKeyBindingProfile baseProfile = new();

    CustomKeyBindingProfile profile = new(baseProfile);

    profile.Name.ShouldBe("Custom", "Name should still be 'Custom'");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_set_custom_name()
  {
    CustomKeyBindingProfile profile = new CustomKeyBindingProfile()
      .WithName("MyProfile");

    profile.Name.ShouldBe("MyProfile", "Name should be customized");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_throw_on_null_name()
  {
    CustomKeyBindingProfile profile = new();

    Should.Throw<ArgumentException>
    (
      () => profile.WithName(null!),
      "Should throw on null name"
    );
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_throw_on_empty_name()
  {
    CustomKeyBindingProfile profile = new();

    Should.Throw<ArgumentException>
    (
      () => profile.WithName(""),
      "Should throw on empty name"
    );
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_remove_binding()
  {
    CustomKeyBindingProfile profile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .Remove(ConsoleKey.D, ConsoleModifiers.Control);

    profile.Name.ShouldBe("Custom", "Profile should be valid");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_remove_exit_key()
  {
    CustomKeyBindingProfile profile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .RemoveExitKey(ConsoleKey.D, ConsoleModifiers.Control);

    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = profile.GetExitKeys();

    exitKeys.Contains((ConsoleKey.D, ConsoleModifiers.Control)).ShouldBeFalse("Ctrl+D should no longer be exit key");
    exitKeys.Contains((ConsoleKey.Enter, ConsoleModifiers.None)).ShouldBeTrue("Enter should still be exit key");
    await Task.CompletedTask;
  }

  public static async Task CustomKeyBindingProfile_should_return_empty_bindings_with_no_base()
  {
    CustomKeyBindingProfile profile = new();

    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> exitKeys = profile.GetExitKeys();

    exitKeys.Count.ShouldBe(0, "Profile with no base should have no exit keys");
    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Should_use_custom_profile_from_ReplOptions()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    CustomKeyBindingProfile customProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .WithName("TestCustomProfile");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customProfile;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile should work with REPL");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_should_take_precedence_over_profile_name()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    CustomKeyBindingProfile customProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .WithName("CustomTakesPrecedence");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customProfile;
        options.KeyBindingProfileName = "Emacs";
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile instance should take precedence over name");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_with_removed_ctrl_d_should_still_allow_exit_via_command()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    CustomKeyBindingProfile customProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile())
      .RemoveExitKey(ConsoleKey.D, ConsoleModifiers.Control)
      .Remove(ConsoleKey.D, ConsoleModifiers.Control);

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customProfile;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Exit command should still work when Ctrl+D is removed");
  }

  [Timeout(5000)]
  public static async Task Custom_profile_based_on_emacs_should_work()
  {
    using TestTerminal terminal = new();
    terminal.QueueLine("exit");

    CustomKeyBindingProfile customProfile = new CustomKeyBindingProfile(new EmacsKeyBindingProfile())
      .WithName("EmacsCustom");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(terminal)
      .AddRepl(options =>
      {
        options.KeyBindingProfile = customProfile;
      })
      .Build();

    await app.RunAsync(["--interactive"]);

    terminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Custom profile based on Emacs should work");
  }
}

}
