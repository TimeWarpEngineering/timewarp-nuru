#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the JSON key binding config search order, startup profile resolution, sample configs, and REPL integration; split from repl-46-key-binding-config-loader.cs.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.KeyBindingConfigLoaderTestsSearch
{
[TestTag("REPL")]
public class KeyBindingConfigSearchTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<KeyBindingConfigSearchTests>();

  public static async Task Search_should_prefer_environment_then_project_then_user()
  {
    string root = Path.Combine(Path.GetTempPath(), "nuru-kb-" + Guid.NewGuid().ToString("N"));
    string project = Path.Combine(root, "project");
    string user = Path.Combine(root, "user");
    try
    {
      Directory.CreateDirectory(Path.Combine(project, ".nuru"));
      Directory.CreateDirectory(Path.Combine(user, ".nuru"));
      string projectFile = Path.Combine(project, ".nuru", "keybindings.json");
      string userFile = Path.Combine(user, ".nuru", "keybindings.json");
      string environmentFile = Path.Combine(root, "env.json");
      await File.WriteAllTextAsync(projectFile, """{"name":"Project","baseProfile":"Vi"}""");
      await File.WriteAllTextAsync(userFile, """{"name":"User","baseProfile":"Emacs"}""");
      await File.WriteAllTextAsync(environmentFile, """{"name":"Env","baseProfile":"VSCode"}""");

      IKeyBindingProfile? environmentKeyBindingProfile = Load(new KeyBindingConfigSearch(environmentFile, project, user));
      environmentKeyBindingProfile.Name.ShouldBe("Env");

      IKeyBindingProfile? projectKeyBindingProfile = Load
      (
        new KeyBindingConfigSearch(Path.Combine(root, "missing.json"), project, user)
      );
      projectKeyBindingProfile.Name.ShouldBe("Project");

      File.Delete(projectFile);
      IKeyBindingProfile? userKeyBindingProfile = Load(new KeyBindingConfigSearch(null, project, user));
      userKeyBindingProfile.Name.ShouldBe("User");

      File.Delete(userFile);
      bool found = KeyBindingConfigLoader.TryLoad
      (
        new KeyBindingConfigSearch(null, project, user),
        out IKeyBindingProfile? noneKeyBindingProfile
      );
      found.ShouldBeFalse();
      noneKeyBindingProfile.ShouldBeNull();

      Should.Throw<KeyBindingConfigException>
      (
        () => KeyBindingConfigLoader.Load(new KeyBindingConfigSearch(null, project, user))
      );

      await File.WriteAllTextAsync(environmentFile, "{");
      await File.WriteAllTextAsync(projectFile, """{"name":"Project","baseProfile":"Vi"}""");
      KeyBindingConfigException invalidKeyBindingConfigException = Should.Throw<KeyBindingConfigException>
      (
        () => KeyBindingConfigLoader.TryLoad
        (
          new KeyBindingConfigSearch(environmentFile, project, user),
          out IKeyBindingProfile? _
        )
      );
      invalidKeyBindingConfigException.Message.ShouldContain(environmentFile);
      invalidKeyBindingConfigException.Message.ShouldContain("Invalid key binding JSON");
    }
    finally
    {
      if (Directory.Exists(root))
      {
        Directory.Delete(root, recursive: true);
      }
    }

    await Task.CompletedTask;
  }

  public static async Task ResolveStartupProfile_should_let_explicit_choices_win()
  {
    string root = Path.Combine(Path.GetTempPath(), "nuru-kb-" + Guid.NewGuid().ToString("N"));
    try
    {
      Directory.CreateDirectory(root);
      string environmentFile = Path.Combine(root, "env.json");
      await File.WriteAllTextAsync(environmentFile, """{"name":"FromFile","baseProfile":"Emacs"}""");
      KeyBindingConfigSearch keyBindingConfigSearch = new(environmentFile, root, root);

      CustomKeyBindingProfile explicitCustomKeyBindingProfile = new CustomKeyBindingProfile().WithName("Explicit");
      IKeyBindingProfile chosenKeyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile
      (
        explicitCustomKeyBindingProfile,
        KeyBindingProfileName.Vi,
        keyBindingConfigSearch
      );
      chosenKeyBindingProfile.ShouldBeSameAs(explicitCustomKeyBindingProfile);

      IKeyBindingProfile namedKeyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile(null, KeyBindingProfileName.Emacs, keyBindingConfigSearch);
      (namedKeyBindingProfile is EmacsKeyBindingProfile).ShouldBeTrue("An explicit profile name skips config files");
      namedKeyBindingProfile.Name.ShouldBe("Emacs");

      await File.WriteAllTextAsync(environmentFile, "{");
      IKeyBindingProfile stillNamedKeyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile(null, KeyBindingProfileName.Vi, keyBindingConfigSearch);
      (stillNamedKeyBindingProfile is ViKeyBindingProfile).ShouldBeTrue("A bad config file is not read when the name is explicit");

      await File.WriteAllTextAsync(environmentFile, """{"name":"FromFile","baseProfile":"VSCode"}""");
      IKeyBindingProfile discoveredKeyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile(null, KeyBindingProfileName.Default, keyBindingConfigSearch);
      discoveredKeyBindingProfile.Name.ShouldBe("FromFile");

      File.Delete(environmentFile);
      IKeyBindingProfile fallbackKeyBindingProfile = KeyBindingConfigLoader.ResolveStartupProfile(null, KeyBindingProfileName.Default, keyBindingConfigSearch);
      (fallbackKeyBindingProfile is DefaultKeyBindingProfile).ShouldBeTrue();
    }
    finally
    {
      if (Directory.Exists(root))
      {
        Directory.Delete(root, recursive: true);
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Sample_configs_should_load()
  {
    string root = FindRepoRoot();
    string[] samples =
    [
      Path.Combine(root, "samples", "configuration", "emacs-enhanced.json"),
      Path.Combine(root, "samples", "configuration", "vi-enhanced.json"),
      Path.Combine(root, "samples", "configuration", "minimal.json")
    ];

    string[] names = ["EmacsEnhanced", "ViEnhanced", "Minimal"];
    for (int index = 0; index < samples.Length; index++)
    {
      CustomKeyBindingProfile customKeyBindingProfile = KeyBindingConfigLoader.LoadFromFile(samples[index]);
      customKeyBindingProfile.Name.ShouldBe(names[index], samples[index]);
    }

    await Task.CompletedTask;
  }

  public static async Task CreateDefaultSearch_should_use_the_process_locations()
  {
    KeyBindingConfigSearch keyBindingConfigSearch = KeyBindingConfigLoader.CreateDefaultSearch();
    keyBindingConfigSearch.ProjectDirectory.ShouldBe(Directory.GetCurrentDirectory());
    keyBindingConfigSearch.EnvironmentVariablePath.ShouldBe
    (
      Environment.GetEnvironmentVariable(KeyBindingConfigLoader.EnvironmentVariableName)
    );
    keyBindingConfigSearch.UserProfileDirectory.ShouldBe
    (
      Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
    );
    await Task.CompletedTask;
  }

  [Timeout(5000)]
  public static async Task Loaded_profile_should_run_in_the_repl()
  {
    using TestTerminal testTerminal = new();
    testTerminal.QueueLine("exit");

    CustomKeyBindingProfile customKeyBindingProfile = KeyBindingConfigLoader.LoadFromJson
    (
      """
      {"name":"FromJson","baseProfile":"Default"}
      """
    );

    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .AddRepl(replOptions =>
      {
        replOptions.KeyBindingProfile = customKeyBindingProfile;
        replOptions.WelcomeMessage = null;
      })
      .Build();

    await nuruApp.RunAsync(["--interactive"]);

    testTerminal.OutputContains("Goodbye!").ShouldBeTrue("A JSON profile should drive the REPL");
  }

  private static IKeyBindingProfile Load(KeyBindingConfigSearch keyBindingConfigSearch)
  {
    bool found = KeyBindingConfigLoader.TryLoad(keyBindingConfigSearch, out IKeyBindingProfile? keyBindingProfile);
    found.ShouldBeTrue();
    keyBindingProfile.ShouldNotBeNull();
    return keyBindingProfile!;
  }

  private static string FindRepoRoot()
  {
    string? directory = Directory.GetCurrentDirectory();
    while (directory is not null)
    {
      if (File.Exists(Path.Combine(directory, "timewarp-nuru.slnx")))
      {
        return directory;
      }

      directory = Path.GetDirectoryName(directory);
    }

    throw new InvalidOperationException("Could not find timewarp-nuru.slnx from the current directory.");
  }
}
}
