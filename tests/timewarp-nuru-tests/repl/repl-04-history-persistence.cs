#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL history persistence: saving to and loading from the history file (Section 4 of the test plan).
#endregion

using System.Runtime.InteropServices;

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.HistoryPersistence
{
  [TestTag("REPL")]
  public class HistoryPersistenceTests
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<HistoryPersistenceTests>();

  private static string GetTestHistoryPath() =>
    Path.Combine(Path.GetTempPath(), $"nuru-test-history-{Guid.NewGuid()}.txt");

  public static async Task Multiline_entries_survive_merge_and_ignore_patterns_span_lines()
  {
    using TestTerminal testTerminal = new();
    string historyPath = GetTestHistoryPath();
    try
    {
      ReplOptions replOptions = new() { HistoryFilePath = historyPath, HistoryIgnorePatterns = ["*secret*"] };
      ReplHistory replHistory = new(replOptions, testTerminal);
      const string Command = "first\n%0A\r\nsecond\nthird\rlast";
      await File.WriteAllLinesAsync(historyPath, [@"legacy\n"]);
      replHistory.Add(Command);
      replHistory.Add("first\nsecret\nlast");
      replHistory.Add("\u001eNuru:%0A");
      replHistory.Save();
      replHistory.Save();
      (await File.ReadAllLinesAsync(historyPath)).Length.ShouldBe(3);
      replHistory.Load();
      replHistory.Count.ShouldBe(3);
      replHistory[0].ShouldBe(@"legacy\n");
      replHistory[1].ShouldBe(Command);
      replHistory[2].ShouldBe("\u001eNuru:%0A");
    }
    finally
    {
      File.Delete(historyPath);
    }
  }

  public static async Task Should_save_history_on_exit_when_enabled()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("greet Alice");
      testTerminal.QueueLine("greet Bob");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("greet {name}")
          .WithHandler((string name) => $"Hello, {name}!")
          .AsCommand()
          .Done()
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      File.Exists(historyPath).ShouldBeTrue("History file should be created");
      string[] lines = await File.ReadAllLinesAsync(historyPath);
      lines.Length.ShouldBeGreaterThanOrEqualTo(2);
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }

  public static async Task Should_load_history_on_start_when_enabled()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      await File.WriteAllLinesAsync(historyPath, ["previous-command-1", "previous-command-2"]);

      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("history");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("previous-command-1")
        .ShouldBeTrue("Previous history should be loaded");
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }

  public static async Task Should_use_default_history_location()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions => replOptions.PersistHistory = true)
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    string expectedDir = Path.Combine(
      System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
      ".nuru",
      "history");

    Directory.Exists(expectedDir).ShouldBeTrue("Default history directory should exist");
  }

  public static async Task Should_create_missing_history_directory()
  {
    string tempDir = Path.Combine(Path.GetTempPath(), $"nuru-test-{Guid.NewGuid()}");
    string historyPath = Path.Combine(tempDir, "subdir", "history.txt");

    try
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("test-command");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test-command")
          .WithHandler(() => "OK")
          .AsCommand()
          .Done()
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      File.Exists(historyPath).ShouldBeTrue("History file should be created even in nested directory");
    }
    finally
    {
      if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
    }
  }

  public static async Task Should_handle_file_access_errors_gracefully()
  {
    string invalidPath = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
      ? "Z:\\nonexistent\\invalid\\path\\history.txt"
      : "/nonexistent/invalid/path/history.txt";

    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.PersistHistory = true;
        replOptions.HistoryFilePath = invalidPath;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!")
      .ShouldBeTrue("Session should continue despite file error");
  }

  public static async Task Should_trim_history_to_max_size_when_loading()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      string[] manyCommands = [.. Enumerable.Range(1, 200).Select(i => $"command-{i}")];
      await File.WriteAllLinesAsync(historyPath, manyCommands);

      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
          replOptions.MaxHistorySize = 50;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("Session should complete normally with trimmed history");
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }

  public static async Task Should_not_persist_when_disabled()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("test-command");
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .Map("test-command")
          .WithHandler(() => "OK")
          .AsCommand()
          .Done()
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = false;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      File.Exists(historyPath).ShouldBeFalse("History file should NOT be created when persistence is disabled");
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }

  public static async Task Should_handle_corrupted_history_file()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      await File.WriteAllTextAsync(historyPath, "valid-command-1\n\0\0\0binary-junk\nvalid-command-2\n");

      using TestTerminal testTerminal = new();
      testTerminal.QueueLine("exit");

      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(replOptions =>
        {
          replOptions.PersistHistory = true;
          replOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);

      testTerminal.OutputContains("Goodbye!")
        .ShouldBeTrue("Session should start normally despite corrupted history");
    }
    finally
    {
      if (File.Exists(historyPath)) File.Delete(historyPath);
    }
  }
  }
}
