#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins that the key binding catalog matches each built-in profile and that the REPL command prints it.
#endregion

#region Design
// A custom profile keeps a base that binds Enter, because the line editor submits on Enter. The listing
// still uses the custom name, not the base.
// With no explicit profile, the reader loads the JSON file, and the listing must name that profile instead
// of silently printing Default.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.KeyBindingCatalogTests
{

[TestTag("REPL")]
public class KeyBindingCatalogTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<KeyBindingCatalogTests>();

  private sealed class EmptyRoutes : IReplRouteProvider
  {
    public IReadOnlyList<string> GetCommandPrefixes() => [];

    public IEnumerable<CompletionCandidate> GetCompletions(string[] args, bool hasTrailingSpace) => [];

    public bool IsKnownCommand(string token) => false;
  }

  public static Task Should_match_every_built_in_profile()
  {
    AssertCatalogMatchesProfile(new DefaultKeyBindingProfile());
    AssertCatalogMatchesProfile(new EmacsKeyBindingProfile());
    AssertCatalogMatchesProfile(new ViKeyBindingProfile());
    AssertCatalogMatchesProfile(new VSCodeKeyBindingProfile());
    return Task.CompletedTask;
  }

  public static Task Should_format_default_bindings_by_category()
  {
    string text = KeyBindingCatalog.Render("Default", key: null, function: null, detailed: false);

    text.ShouldContain("Profile: Default");
    text.ShouldContain("Basic editing functions");
    text.ShouldContain(new string('=', "Basic editing functions".Length));
    text.ShouldContain("Cursor movement functions");
    text.ShouldContain("BeginningOfLine");
    text.ShouldContain("Ctrl+a");
    text.ShouldContain("Home");
    text.ShouldContain("Key");
    text.ShouldContain("Function");
    text.ShouldContain("Description");
    return Task.CompletedTask;
  }

  public static Task Should_filter_by_function_name()
  {
    IReadOnlyList<KeyBindingRow> rows = KeyBindingCatalog.List("Default", function: "BeginningOfLine");

    rows.Count.ShouldBe(2);
    rows.ShouldContain(keyBindingRow => keyBindingRow.Key == "Ctrl+a");
    rows.ShouldContain(keyBindingRow => keyBindingRow.Key == "Home");
    rows.ShouldAllBe(keyBindingRow => keyBindingRow.Function == "BeginningOfLine");

    IReadOnlyList<KeyBindingRow> folded = KeyBindingCatalog.List("Default", function: "beginningofline");
    folded.Count.ShouldBe(rows.Count);
    return Task.CompletedTask;
  }

  public static Task Should_filter_by_exact_chord_and_by_substring()
  {
    IReadOnlyList<KeyBindingRow> exact = KeyBindingCatalog.List("Default", key: "Ctrl+a");
    exact.Count.ShouldBe(1);
    exact[0].Function.ShouldBe("BeginningOfLine");

    IReadOnlyList<KeyBindingRow> folded = KeyBindingCatalog.List("Default", key: "ctrl+a");
    folded.Count.ShouldBe(1);
    folded[0].Function.ShouldBe("BeginningOfLine");

    IReadOnlyList<KeyBindingRow> arrows = KeyBindingCatalog.List("Default", key: "Arrow");
    arrows.ShouldContain(keyBindingRow => keyBindingRow.Key == "LeftArrow");
    arrows.ShouldAllBe(keyBindingRow => keyBindingRow.Key.Contains("Arrow", StringComparison.OrdinalIgnoreCase));
    return Task.CompletedTask;
  }

  public static Task Should_render_a_detailed_block()
  {
    string text = KeyBindingCatalog.Render("Default", key: "Ctrl+a", function: null, detailed: true);

    text.ShouldContain("Ctrl+a");
    text.ShouldContain("Function: BeginningOfLine");
    text.ShouldContain("Category:");
    text.ShouldContain("Description:");
    return Task.CompletedTask;
  }

  public static Task Should_reject_an_unknown_profile()
  {
    ArgumentException argumentException = Should.Throw<ArgumentException>(() => KeyBindingCatalog.List("Nope"));
    argumentException.Message.ShouldContain("Emacs");
    argumentException.Message.ShouldContain("Valid profiles");
    argumentException.Message.ShouldNotContain("Parameter");
    return Task.CompletedTask;
  }

  public static Task Should_say_when_nothing_matches()
  {
    string text = KeyBindingCatalog.Render("Default", key: null, function: "NotARealFunction", detailed: false);
    text.ShouldContain("Profile: Default");
    text.ShouldContain("No key bindings match.");
    return Task.CompletedTask;
  }

  public static async Task Should_list_the_command_in_cli_help_when_enabled()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl()
      .ConfigureHelp(helpOptions => helpOptions.ShowReplCommandsInCli = true)
      .Build();

    int exitCode = await nuruApp.RunAsync(["--help"]);

    exitCode.ShouldBe(0);
    testTerminal.OutputContains("key-bindings").ShouldBeTrue();
    testTerminal.OutputContains("Show REPL key bindings").ShouldBeTrue();
  }

  public static Task Should_show_the_quote_key_for_possible_completions()
  {
    IReadOnlyList<KeyBindingRow> rows = KeyBindingCatalog.List("Default", key: "Alt+'");
    rows.Count.ShouldBe(1);
    rows[0].Function.ShouldBe("PossibleCompletions");
    rows[0].Key.ShouldBe("Alt+'");
    return Task.CompletedTask;
  }

  public static Task Should_round_trip_displayed_chords()
  {
    AssertRoundTrip(ConsoleKey.A, ConsoleModifiers.Control, "Ctrl+a");
    AssertRoundTrip(ConsoleKey.OemComma, ConsoleModifiers.Alt | ConsoleModifiers.Shift, "Alt+<");
    AssertRoundTrip(ConsoleKey.OemMinus, ConsoleModifiers.Control, "Ctrl+-");
    return Task.CompletedTask;
  }

  public static Task Should_describe_profile_specific_bindings()
  {
    string emacs = KeyBindingCatalog.Render("Emacs", key: null, function: null, detailed: false);
    emacs.ShouldContain("Ctrl+a");
    emacs.ShouldContain("BeginningOfLine");
    emacs.ShouldNotContain("UpArrow");

    string vi = KeyBindingCatalog.Render("Vi", key: null, function: null, detailed: false);
    vi.ShouldNotContain("PossibleCompletions");

    IReadOnlyList<KeyBindingRow> visualStudio = KeyBindingCatalog.List("VSCode", key: "Ctrl+a");
    visualStudio.Count.ShouldBe(1);
    visualStudio[0].Function.ShouldBe("SelectAll");
    return Task.CompletedTask;
  }

  public static async Task Should_list_bindings_from_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new DefaultKeyBindingProfile();
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("BeginningOfLine").ShouldBeTrue();
    testTerminal.OutputContains("Ctrl+a").ShouldBeTrue();
    testTerminal.OutputContains("Basic editing functions").ShouldBeTrue();
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_filter_bindings_from_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings --function BeginningOfLine");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new DefaultKeyBindingProfile();
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("BeginningOfLine").ShouldBeTrue();
    testTerminal.OutputContains("PreviousHistory").ShouldBeFalse();
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_list_the_emacs_profile_from_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new EmacsKeyBindingProfile();
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Profile: Emacs").ShouldBeTrue();
    testTerminal.OutputContains("BeginningOfLine").ShouldBeTrue();
    testTerminal.OutputContains("UpArrow").ShouldBeFalse();
  }

  public static async Task Should_accept_a_positional_profile_name()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings Emacs");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new DefaultKeyBindingProfile();
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Profile: Emacs").ShouldBeTrue();
    testTerminal.OutputContains("UpArrow").ShouldBeFalse();
  }

  public static async Task Should_report_a_custom_profile_and_still_list_a_built_in()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings");
    testTerminal.QueueLine("key-bindings --profile Default");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new CustomKeyBindingProfile(new DefaultKeyBindingProfile()).WithName("Mine");
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorOutput.ShouldContain("Unknown key binding profile: 'Mine'");
    testTerminal.OutputContains("Profile: Default").ShouldBeTrue();
    testTerminal.OutputContains("BeginningOfLine").ShouldBeTrue();
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_report_a_json_profile_loaded_by_the_reader()
  {
    string configFile = Path.Combine(Path.GetTempPath(), $"nuru-keybindings-{Guid.NewGuid():N}.json");
    string? previous = Environment.GetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName);
    await File.WriteAllTextAsync(configFile, """{"name":"Json","baseProfile":"Default"}""");
    Environment.SetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName, configFile);
    try
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("key-bindings");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions =>
        {
          replOptions.EnableColors = false;
          replOptions.PersistHistory = false;
          replOptions.WelcomeMessage = null;
          replOptions.ShowTiming = false;
        })
        .Build();
      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.ErrorOutput.ShouldContain("Unknown key binding profile: 'Json'");
      testTerminal.OutputContains("Profile: Default").ShouldBeFalse();
      testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
    }
    finally
    {
      Environment.SetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName, previous);
      File.Delete(configFile);
    }
  }

  public static async Task Should_print_usage_for_a_bad_flag_without_leaving_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("key-bindings --profile");
    testTerminal.QueueLine("key-bindings --nope");
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.EnableColors = false;
        replOptions.PersistHistory = false;
        replOptions.WelcomeMessage = null;
        replOptions.ShowTiming = false;
        replOptions.KeyBindingProfile = new DefaultKeyBindingProfile();
      })
      .Build();
    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.ErrorOutput.ShouldContain("Missing value for --profile.");
    testTerminal.ErrorOutput.ShouldContain("Unknown argument '--nope'.");
    testTerminal.ErrorOutput.ShouldContain("Usage: key-bindings [--profile <name>] [--key <chord>] [--function <name>] [--detailed]");
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  private static void AssertCatalogMatchesProfile(IKeyBindingProfile keyBindingProfile)
  {
    using TestTerminal testTerminal = new();
    ReplConsoleReader replConsoleReader = CreateReader(testTerminal, keyBindingProfile);
    Dictionary<(ConsoleKey Key, ConsoleModifiers Modifiers), Func<Task>> bindings = keyBindingProfile.GetBindings(replConsoleReader);
    IReadOnlyList<KeyBindingRow> rows = KeyBindingCatalog.List(keyBindingProfile.Name);

    rows.Count.ShouldBe(bindings.Count, keyBindingProfile.Name);

    HashSet<(ConsoleKey Key, ConsoleModifiers Modifiers)> seen = [];
    foreach (KeyBindingRow keyBindingRow in rows)
    {
      keyBindingRow.Description.ShouldNotBeNullOrWhiteSpace($"{keyBindingProfile.Name} {keyBindingRow.Key}");
      (ConsoleKey consoleKey, ConsoleModifiers consoleModifiers) = KeyBindingComboParser.Parse(keyBindingRow.Key);
      seen.Add((consoleKey, consoleModifiers)).ShouldBeTrue($"{keyBindingProfile.Name} displays {keyBindingRow.Key} twice");
      bindings.ContainsKey((consoleKey, consoleModifiers)).ShouldBeTrue($"{keyBindingProfile.Name} catalog chord {keyBindingRow.Key} is not in the profile");

      if (SkipsMethodParity(keyBindingRow.Function))
      {
        continue;
      }

      Func<Task> expected = KeyBindingActionRegistry.GetAction(keyBindingRow.Function, replConsoleReader);
      bindings[(consoleKey, consoleModifiers)].Method.ShouldBe
      (
        expected.Method,
        $"{keyBindingProfile.Name} {keyBindingRow.Key} should run {keyBindingRow.Function}"
      );
    }

    foreach ((ConsoleKey keyConsoleKey, ConsoleModifiers modifiersConsoleModifiers) in bindings.Keys)
    {
      seen.Contains((keyConsoleKey, modifiersConsoleModifiers)).ShouldBeTrue
      (
        $"{keyBindingProfile.Name} is missing {KeyBindingCatalog.FormatChord(keyConsoleKey, modifiersConsoleModifiers)}"
      );
    }
  }

  private static bool SkipsMethodParity(string function)
  {
    return function is "TabComplete" or "TabCompleteReverse"
      || function.StartsWith("DigitArgument:", StringComparison.Ordinal);
  }

  private static void AssertRoundTrip(ConsoleKey consoleKey, ConsoleModifiers consoleModifiers, string expected)
  {
    string display = KeyBindingCatalog.FormatChord(consoleKey, consoleModifiers);
    display.ShouldBe(expected);
    (ConsoleKey parsedConsoleKey, ConsoleModifiers parsedConsoleModifiers) = KeyBindingComboParser.Parse(display);
    parsedConsoleKey.ShouldBe(consoleKey, expected);
    parsedConsoleModifiers.ShouldBe(consoleModifiers, expected);
  }

  private static ReplConsoleReader CreateReader(TestTerminal testTerminal, IKeyBindingProfile keyBindingProfile)
  {
    ReplOptions optionsReplOptions = new()
    {
      PersistHistory = false,
      EnableColors = false,
      KeyBindingProfile = keyBindingProfile
    };

    return new ReplConsoleReader
    (
      history: [],
      replRouteProvider: new EmptyRoutes(),
      replOptions: optionsReplOptions,
      loggerFactory: null,
      terminal: testTerminal
    );
  }

}

}
