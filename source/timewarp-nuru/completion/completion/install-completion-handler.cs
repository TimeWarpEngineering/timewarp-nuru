#region Purpose
// Installs the generated completion script into each shell's standard location and profile.
#endregion

#region Design
// Uses each shell's auto-load location where one exists (bash-completion and fish directories);
// zsh and PowerShell need a one-time profile edit, which is wrapped in BEGIN/END nuru-completion
// markers so a rerun is detected and not appended twice. Profile edits are skipped when already
// configured, and failures print the snippet for manual setup instead of aborting. Dry-run reports
// the files and profile change without writing. With no shell argument, every shell is attempted
// and failures are counted into the exit code.
// - Locations: bash ~/.local/share/bash-completion/completions/<app>; zsh
//   ~/.local/share/zsh/site-functions/_<app> plus an fpath and compinit block in ~/.zshrc; fish
//   ~/.config/fish/completions/<app>.fish; PowerShell ~/.local/share/nuru/completions/<app>.ps1 plus
//   a loader block in the PowerShell profile that dot-sources every script in that directory.
// - The PowerShell profile is under XDG_CONFIG_HOME (default ~/.config) off Windows; on Windows
//   PowerShell Core's profile is preferred when it exists, else Windows PowerShell's.
// - Accepted shell names are bash, zsh, fish, pwsh and powershell (case-insensitive); an unknown name
//   returns 1. Exit code is 0 on success and 1 on error.
#endregion

namespace TimeWarp.Nuru;

[SuppressMessage("Globalization", "CA1303:Do not pass literals as localized parameters", Justification = "CLI tool output")]
public static class InstallCompletionHandler
{
  private const string NuruMarkerBegin = "# BEGIN nuru-completion";
  private const string NuruMarkerEnd = "# END nuru-completion";

  public static int Install(ITerminal terminal, string appName, string? shell, bool dryRun = false)
  {
    ArgumentNullException.ThrowIfNull(terminal);

    if (string.IsNullOrEmpty(shell))
    {
      return InstallAll(terminal, appName, dryRun);
    }

    return shell.ToLowerInvariant() switch
    {
      "bash" => InstallBash(terminal, appName, dryRun),
      "zsh" => InstallZsh(terminal, appName, dryRun),
      "fish" => InstallFish(terminal, appName, dryRun),
      "pwsh" or "powershell" => InstallPowerShell(terminal, appName, dryRun),
      _ => ReportUnknownShell(terminal, shell)
    };
  }

  private static int InstallAll(ITerminal terminal, string appName, bool dryRun)
  {
    terminal.WriteLine("Installing completions for all shells...");
    terminal.WriteLine();

    int failures = 0;

    if (InstallBash(terminal, appName, dryRun) != 0)
    {
      failures++;
    }

    terminal.WriteLine();

    if (InstallZsh(terminal, appName, dryRun) != 0)
    {
      failures++;
    }

    terminal.WriteLine();

    if (InstallFish(terminal, appName, dryRun) != 0)
    {
      failures++;
    }

    terminal.WriteLine();

    if (InstallPowerShell(terminal, appName, dryRun) != 0)
    {
      failures++;
    }

    if (failures > 0)
    {
      terminal.WriteLine();
      terminal.WriteLine("⚠️  " + failures + " shell(s) had issues during installation.");
      return 1;
    }

    terminal.WriteLine();
    terminal.WriteLine("✅ All shell completions installed successfully!");
    return 0;
  }

  private static int InstallBash(ITerminal terminal, string appName, bool dryRun)
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string completionDir = Path.Combine(homeDir, ".local", "share", "bash-completion", "completions");
    string completionFile = Path.Combine(completionDir, appName);

    string script = DynamicCompletionScriptGenerator.GenerateBash(appName);

    if (dryRun)
    {
      ShowDryRun(terminal, "Bash", completionFile, script, null);
      return 0;
    }

    return WriteCompletionFile(terminal, completionDir, completionFile, script, "Bash", autoLoads: true);
  }

  private static int InstallZsh(ITerminal terminal, string appName, bool dryRun)
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string completionDir = Path.Combine(homeDir, ".local", "share", "zsh", "site-functions");
    string completionFile = Path.Combine(completionDir, "_" + appName);

    string script = DynamicCompletionScriptGenerator.GenerateZsh(appName);

    string? profileSetup = null;
    string zshrcPath = Path.Combine(homeDir, ".zshrc");
    if (!File.Exists(zshrcPath) || !File.ReadAllText(zshrcPath).Contains(".local/share/zsh/site-functions", StringComparison.Ordinal))
    {
      profileSetup = GetZshProfileSetup(completionDir);
    }

    if (dryRun)
    {
      ShowDryRun(terminal, "Zsh", completionFile, script, profileSetup);
      return 0;
    }

    int result = WriteCompletionFile(terminal, completionDir, completionFile, script, "Zsh", autoLoads: false);
    if (result != 0)
    {
      return result;
    }

    if (profileSetup is not null)
    {
      AppendToProfileIfNeeded(terminal, zshrcPath, profileSetup, "Zsh", "~/.zshrc");
    }

    return 0;
  }

  private static int InstallFish(ITerminal terminal, string appName, bool dryRun)
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string completionDir = Path.Combine(homeDir, ".config", "fish", "completions");
    string completionFile = Path.Combine(completionDir, appName + ".fish");

    string script = DynamicCompletionScriptGenerator.GenerateFish(appName);

    if (dryRun)
    {
      ShowDryRun(terminal, "Fish", completionFile, script, null);
      return 0;
    }

    return WriteCompletionFile(terminal, completionDir, completionFile, script, "Fish", autoLoads: true);
  }

  private static int InstallPowerShell(ITerminal terminal, string appName, bool dryRun)
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string completionDir = Path.Combine(homeDir, ".local", "share", "nuru", "completions");
    string completionFile = Path.Combine(completionDir, appName + ".ps1");

    string script = DynamicCompletionScriptGenerator.GeneratePowerShell(appName);

    string? profileSetup = null;
    string profilePath = GetPowerShellProfilePath();
    if (!string.IsNullOrEmpty(profilePath) && (!File.Exists(profilePath) || !File.ReadAllText(profilePath).Contains("nuru/completions", StringComparison.Ordinal)))
    {
      profileSetup = GetPowerShellProfileSetup(completionDir);
    }

    if (dryRun)
    {
      ShowDryRun(terminal, "PowerShell", completionFile, script, profileSetup);
      return 0;
    }

    int result = WriteCompletionFile(terminal, completionDir, completionFile, script, "PowerShell", autoLoads: false);
    if (result != 0)
    {
      return result;
    }

    if (profileSetup is not null)
    {
      AppendToProfileIfNeeded(terminal, profilePath, profileSetup, "PowerShell", "$PROFILE");
    }

    return 0;
  }

  private static void AppendToProfileIfNeeded(ITerminal terminal, string profilePath, string setupContent, string shellName, string profileDisplayName)
  {
    try
    {
      if (File.Exists(profilePath) && File.ReadAllText(profilePath).Contains(NuruMarkerBegin, StringComparison.Ordinal))
      {
        terminal.WriteLine("✅ " + shellName + " profile already configured (found marker in " + profileDisplayName + ")");
        return;
      }

      string? profileDir = Path.GetDirectoryName(profilePath);
      if (!string.IsNullOrEmpty(profileDir) && !Directory.Exists(profileDir))
      {
        Directory.CreateDirectory(profileDir);
        terminal.WriteLine("📁 Created profile directory: " + profileDir);
      }

      string contentToAppend = Environment.NewLine + setupContent + Environment.NewLine;
      File.AppendAllText(profilePath, contentToAppend);
      terminal.WriteLine("✅ Added Nuru completion loader to " + profileDisplayName);
      terminal.WriteLine("   Restart your shell or source your profile to activate.");
    }
    catch (IOException ioException)
    {
      terminal.WriteErrorLine("⚠️  Could not auto-configure " + profileDisplayName + ": " + ioException.Message);
      terminal.WriteErrorLine("   Please add the following to your " + profileDisplayName + " manually:");
      terminal.WriteErrorLine(string.Empty);
      terminal.WriteErrorLine(setupContent);
    }
    catch (UnauthorizedAccessException unauthorizedAccessException)
    {
      terminal.WriteErrorLine("⚠️  Could not auto-configure " + profileDisplayName + ": " + unauthorizedAccessException.Message);
      terminal.WriteErrorLine("   Please add the following to your " + profileDisplayName + " manually:");
      terminal.WriteErrorLine(string.Empty);
      terminal.WriteErrorLine(setupContent);
    }
  }

  private static int WriteCompletionFile(ITerminal terminal, string directory, string filePath, string content, string shellName, bool autoLoads)
  {
    try
    {
      if (!Directory.Exists(directory))
      {
        Directory.CreateDirectory(directory);
        terminal.WriteLine("📁 Created directory: " + directory);
      }

      File.WriteAllText(filePath, content);
      terminal.WriteLine("✅ " + shellName + " completion installed to: " + filePath);

      if (autoLoads)
      {
        terminal.WriteLine("   This location auto-loads - restart your shell or source the file.");
      }
      else
      {
        terminal.WriteLine("   See one-time setup instructions below (if any).");
      }

      return 0;
    }
    catch (IOException ioException)
    {
      terminal.WriteErrorLine("❌ Failed to install " + shellName + " completion: " + ioException.Message);
      return 1;
    }
    catch (UnauthorizedAccessException unauthorizedAccessException)
    {
      terminal.WriteErrorLine("❌ Failed to install " + shellName + " completion: " + unauthorizedAccessException.Message);
      return 1;
    }
  }

  private static void ShowDryRun(ITerminal terminal, string shellName, string filePath, string script, string? profileSetup)
  {
    terminal.WriteLine("🔍 Dry run for " + shellName + ":");
    terminal.WriteLine("   Would write to: " + filePath);
    terminal.WriteLine("   Script size: " + script.Length + " bytes");

    if (profileSetup is not null)
    {
      terminal.WriteLine();
      terminal.WriteLine("   Would require one-time profile setup:");
      terminal.WriteLine(profileSetup);
    }
  }

  private static string GetZshProfileSetup(string completionDir)
  {
    return $"""
    {NuruMarkerBegin}
    # Add Nuru completions to fpath
    fpath=({completionDir} $fpath)
    autoload -Uz compinit && compinit
    {NuruMarkerEnd}
    """;
  }

  private static string GetPowerShellProfileSetup(string completionDir)
  {
    return $$"""
    # Nuru completions - lazy load pattern
    {{NuruMarkerBegin}}
    $nuruCompletionPath = "{{completionDir}}"
    if (Test-Path $nuruCompletionPath) {
        Get-ChildItem "$nuruCompletionPath/*.ps1" -ErrorAction SilentlyContinue | ForEach-Object {
            . $_.FullName
        }
    }
    {{NuruMarkerEnd}}
    """;
  }

  private static string GetPowerShellProfilePath()
  {
    string homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
      string? xdgConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
      string configDir = !string.IsNullOrEmpty(xdgConfig)
        ? xdgConfig
        : Path.Combine(homeDir, ".config");
      return Path.Combine(configDir, "powershell", "Microsoft.PowerShell_profile.ps1");
    }

    string corePath = Path.Combine(homeDir, "Documents", "PowerShell", "Microsoft.PowerShell_profile.ps1");
    if (File.Exists(corePath))
    {
      return corePath;
    }

    return Path.Combine(homeDir, "Documents", "WindowsPowerShell", "Microsoft.PowerShell_profile.ps1");
  }

  private static int ReportUnknownShell(ITerminal terminal, string shell)
  {
    terminal.WriteErrorLine("❌ Unknown shell: " + shell);
    terminal.WriteErrorLine("   Supported shells: bash, zsh, fish, pwsh");
    return 1;
  }
}
