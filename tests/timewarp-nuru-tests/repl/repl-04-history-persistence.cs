#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins REPL history persistence: saving to and loading from the history file (Section 4 of the test plan).
#endregion

#region Design
// The standalone Linux test uses setsid to probe the lock from another terminal session.
// Mutex ownership is thread-affine, so the acquiring thread waits synchronously for the child.
#endregion

#if !JARIBU_MULTI
if (args is ["--probe-history-mutex"])
{
  using Mutex mutex = ReplHistory.CreateHistoryMutex();
  if (!mutex.WaitOne(0)) return 0;
  mutex.ReleaseMutex();
  return 1;
}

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

  public static async Task Multiline_entries_survive_compaction_and_ignore_patterns_span_lines()
  {
    using TestTerminal testTerminal = new();
    string historyPath = GetTestHistoryPath();
    try
    {
      ReplOptions replOptions = new() { PersistHistory = true, HistoryFilePath = historyPath, HistoryIgnorePatterns = ["*secret*"] };
      ReplHistory replHistory = new(replOptions, testTerminal);
      const string Command = "first\n%0A\r\nsecond\nthird\rlast";
      await File.WriteAllLinesAsync(historyPath, [@"legacy\n"]);
      replHistory.Add(Command);
      replHistory.Add("first\nsecret\nlast");
      replHistory.Add("\u001eNuru:%0A");
      replHistory.Add("\u001eNuru:%0A");
      (await File.ReadAllLinesAsync(historyPath)).Length.ShouldBe(4);
      replHistory.Load();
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

  public static async Task Should_save_history_when_enabled()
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

  public static async Task Tests_disable_history_by_default()
  {
    new ReplOptions().PersistHistory.ShouldBeFalse();
    await Task.CompletedTask;
  }

  public static async Task Should_append_before_disposal_and_clear_across_sessions()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      await File.WriteAllTextAsync(historyPath, "previous");
      using TestTerminal testTerminal = new();
      ReplOptions replOptions = new() { PersistHistory = true, HistoryFilePath = historyPath };
      ReplHistory replHistory = new(replOptions, testTerminal);
      replHistory.Load();
      replHistory.Add("latest");
      replHistory.Add("latest");
      replHistory.Add("password hidden");
      replHistory.Count.ShouldBe(2);
      (await File.ReadAllLinesAsync(historyPath)).ShouldBe((string[])["previous", "latest", "latest"]);

      testTerminal.QueueLine("clear-history");
      testTerminal.QueueLine("exit");
      NuruApp nuruApp = NuruApp.CreateBuilder()
        .UseTerminal(testTerminal)
        .AddRepl(sessionReplOptions =>
        {
          sessionReplOptions.PersistHistory = true;
          sessionReplOptions.HistoryFilePath = historyPath;
        })
        .Build();

      await nuruApp.RunAsync(["--interactive"]);
      File.Exists(historyPath).ShouldBeFalse();
      ReplHistory freshReplHistory = new(replOptions, testTerminal);
      freshReplHistory.Load();
      freshReplHistory.Count.ShouldBe(0);

      replHistory.Add("latest");
      (await File.ReadAllLinesAsync(historyPath)).ShouldBe((string[])["latest"]);
    }
    finally
    {
      File.Delete(historyPath);
    }
  }

#if !JARIBU_MULTI
  public static async Task Should_share_history_mutex_across_terminal_sessions()
  {
    if (!OperatingSystem.IsLinux()) return;

    await Task.Run(ProbeHistoryMutex);
  }

  private static void ProbeHistoryMutex()
  {
    string[] arguments = Path.GetFileName(Environment.ProcessPath) == "dotnet"
      ? ["--wait", Environment.ProcessPath!, Environment.GetCommandLineArgs()[0], "--probe-history-mutex"]
      : ["--wait", Environment.ProcessPath!, "--probe-history-mutex"];

    using Mutex mutex = ReplHistory.CreateHistoryMutex();
    mutex.WaitOne(TimeSpan.FromSeconds(10)).ShouldBeTrue();
    try
    {
      int exitCode = TimeWarp.Amuru.Shell.Builder("setsid")
        .WithArguments(arguments)
        .WithTimeout(TimeSpan.FromSeconds(10))
        .RunAsync().GetAwaiter().GetResult();
      exitCode.ShouldBe(0, "A separate terminal must see the held mutex");
    }
    finally
    {
      mutex.ReleaseMutex();
    }
  }
#endif

  public static async Task Should_clear_before_the_first_save_without_warning()
  {
    string directory = GetTestHistoryPath();
    using TestTerminal testTerminal = new();
    ReplOptions replOptions = new()
    {
      PersistHistory = true,
      HistoryFilePath = Path.Combine(directory, "history")
    };

    new ReplHistory(replOptions, testTerminal).Clear();

    testTerminal.OutputContains("Warning:").ShouldBeFalse();
    Directory.Exists(directory).ShouldBeFalse();
    await Task.CompletedTask;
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
    string invalidPath = Path.GetTempPath();

    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("test-command");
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

    testTerminal.OutputContains("Warning:").ShouldBeTrue();
    testTerminal.OutputContains("Goodbye!").ShouldBeTrue();
  }

  public static async Task Should_trim_history_to_max_size_when_loading()
  {
    string historyPath = GetTestHistoryPath();
    try
    {
      string[] manyCommands = [.. Enumerable.Range(1, 200).Select(i => $"command-{i}")];
      await File.WriteAllLinesAsync(historyPath, [.. manyCommands, "command-152", "", "command-151"]);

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

      string[] expected = [.. manyCommands.Skip(152), "command-152", "command-151"];
      (await File.ReadAllLinesAsync(historyPath)).ShouldBe(expected);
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
