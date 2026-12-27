#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Exercise the Linux shortcuts through the reader, including submission and undo.
#endregion

#region Design
// The standalone --pty mode is driven by ci-standalone/linux-shortcuts-pty.cs. Each prompt starts
// with the same history so an earlier submission cannot mask a failed history shortcut.
#endregion

#if !JARIBU_MULTI
if (args is ["--pty"])
{
  await TimeWarp.Nuru.Tests.ReplTests.LinuxShortcuts.ShortcutTests.RunTerminalAsync();
  return 0;
}

return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.LinuxShortcuts
{

[TestTag("REPL")]
public class ShortcutTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<ShortcutTests>();

  private sealed class Routes : IReplRouteProvider
  {
    public IReadOnlyList<string> GetCommandPrefixes() => ["status", "start"];
    public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace) =>
      [new("status", null, CompletionType.Command), new("start", null, CompletionType.Command)];
    public bool IsKnownCommand(string token) => false;
  }

  private static ReplConsoleReader Reader(ITerminal terminal, IKeyBindingProfile keyBindingProfile) =>
    new(["first", "last arg"], new Routes(), new ReplOptions { KeyBindingProfile = keyBindingProfile, EnableColors = false }, null, terminal);

  private sealed class ProbeProfile(ITerminal terminal) : IKeyBindingProfile
  {
    public string Name => "Probe";
    public bool? SignalKeysDisabled { get; private set; }

    public Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> GetBindings(ReplConsoleReader replConsoleReader) =>
      new()
      {
        [(ConsoleKey.Enter, 0)] = () =>
        {
          SignalKeysDisabled = terminal.TreatControlCAsInput;
          return Task.CompletedTask;
        }
      };

    public HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> GetExitKeys() => [(ConsoleKey.Enter, 0)];
  }

  public static async Task Should_keep_signal_keys_disabled_during_linux_handlers_and_restore_afterwards()
  {
    using TestTerminal testTerminal = new();
    ProbeProfile probeProfile = new(testTerminal);
    testTerminal.QueueKey(ConsoleKey.Enter);
    await Reader(testTerminal, probeProfile).ReadLineAsync("> ");
    probeProfile.SignalKeysDisabled.ShouldBe(OperatingSystem.IsLinux());
    testTerminal.TreatControlCAsInput.ShouldBeFalse();
  }

  public static async Task Should_undo_and_submit_with_linux_key_codes()
  {
    IKeyBindingProfile[] keyBindingProfiles = [new DefaultKeyBindingProfile(), new EmacsKeyBindingProfile()];
    foreach (IKeyBindingProfile keyBindingProfile in keyBindingProfiles)
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueKey(ConsoleKey.P, alt: true);
      testTerminal.QueueKey(ConsoleKey.Backspace);
      testTerminal.QueueKey(ConsoleKey.D7, ctrl: true);
      testTerminal.QueueKey(ConsoleKey.Enter, ctrl: true);
      testTerminal.QueueKey(ConsoleKey.N, alt: true);
      testTerminal.QueueKey(ConsoleKey.Enter);
      ReplConsoleReader replConsoleReader = Reader(testTerminal, keyBindingProfile);
      (await replConsoleReader.ReadLineAsync("> ")).ShouldBe("first");
      testTerminal.TreatControlCAsInput.ShouldBeFalse();
    }
  }

#if !JARIBU_MULTI
  internal static async Task RunTerminalAsync()
  {
    TimeWarpTerminal timeWarpTerminal = TimeWarpTerminal.Default;
    IKeyBindingProfile[] keyBindingProfiles = [new DefaultKeyBindingProfile(), new EmacsKeyBindingProfile(), new ViKeyBindingProfile(), new VSCodeKeyBindingProfile()];
    foreach (IKeyBindingProfile keyBindingProfile in keyBindingProfiles)
    {
      for (int index = 0; index < (keyBindingProfile is DefaultKeyBindingProfile or EmacsKeyBindingProfile ? 9 : 2); index++)
      {
        string? line = await Reader(timeWarpTerminal, keyBindingProfile).ReadLineAsync($"{keyBindingProfile.Name}/{index}> ");
        await timeWarpTerminal.WriteLineAsync($"accepted[{line}]");
        timeWarpTerminal.TreatControlCAsInput.ShouldBeFalse();
      }
    }
  }
#endif
}

}
