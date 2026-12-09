#region Purpose
// ReplConsoleReader partial with cross-platform clipboard access via native OS tools.
#endregion

#region Design
// Shells out to OS clipboard tools through Shell.Builder instead of linking a clipboard library, so
// a missing tool degrades to a no-op or null rather than a load failure.
// Errors are swallowed on purpose: headless sessions and CI have no clipboard and must not break
// editing. Text goes to tools via stdin, not argv, to avoid quoting problems.
// Linux probes pwsh, then Windows tools for WSL, then xclip, then xsel; clip.exe is write-only,
// so only the setter uses it. Tool availability is probed once and cached in ClipboardToolCache.
// - Windows uses PowerShell Get-Clipboard/Set-Clipboard with -NoProfile (a chatty profile would
//   pollute the clipboard read and slow every call). Text is piped via stdin; building the whole
//   invocation as one argv element makes PowerShell ignore the -Command switch.
// - macOS uses pbpaste/pbcopy. Linux fallback order for reading is pwsh, powershell.exe (WSL),
//   xclip, xsel; for writing it is pwsh, clip.exe (WSL), xclip, xsel. Linux-only tools are probed
//   only when running on Linux.
#endregion

namespace TimeWarp.Nuru;

#pragma warning disable CA1031 // Do not catch general exception types - clipboard access can fail for many OS-specific reasons
#pragma warning disable RCS1075 // Avoid empty catch clause - clipboard failures are intentionally swallowed

public sealed partial class ReplConsoleReader
{
  private static async Task<string?> GetClipboardTextAsync()
  {
    try
    {
      if (OperatingSystem.IsWindows())
      {
        return await GetWindowsClipboardAsync().ConfigureAwait(false);
      }
      else if (OperatingSystem.IsMacOS())
      {
        return await GetMacOSClipboardAsync().ConfigureAwait(false);
      }
      else if (OperatingSystem.IsLinux())
      {
        return await GetLinuxClipboardAsync().ConfigureAwait(false);
      }
    }
    catch (Exception)
    {
    }

    return null;
  }

  private static async Task SetClipboardTextAsync(string text)
  {
    if (string.IsNullOrEmpty(text))
      return;

    try
    {
      if (OperatingSystem.IsWindows())
      {
        await SetWindowsClipboardAsync(text).ConfigureAwait(false);
      }
      else if (OperatingSystem.IsMacOS())
      {
        await SetMacOSClipboardAsync(text).ConfigureAwait(false);
      }
      else if (OperatingSystem.IsLinux())
      {
        await SetLinuxClipboardAsync(text).ConfigureAwait(false);
      }
    }
    catch (Exception)
    {
    }
  }

  private static async Task<string?> GetWindowsClipboardAsync()
  {
    CommandOutput commandOutput = await Shell.Builder("powershell")
      .WithArguments("-NoProfile", "-Command", "Get-Clipboard")
      .WithNoValidation()
      .CaptureAsync()
      .ConfigureAwait(false);
    return commandOutput.Success ? commandOutput.Stdout.TrimEnd('\r', '\n') : null;
  }

  private static async Task SetWindowsClipboardAsync(string text)
  {
    await Shell.Builder("powershell")
      .WithArguments("-NoProfile", "-Command", "$input | Set-Clipboard")
      .WithStandardInput(text)
      .WithNoValidation()
      .RunAsync()
      .ConfigureAwait(false);
  }

  private static async Task<string?> GetMacOSClipboardAsync()
  {
    CommandOutput commandOutput = await Shell.Builder("pbpaste")
      .WithNoValidation()
      .CaptureAsync()
      .ConfigureAwait(false);
    return commandOutput.Success ? commandOutput.Stdout : null;
  }

  private static async Task SetMacOSClipboardAsync(string text)
  {
    await Shell.Builder("pbcopy")
      .WithStandardInput(text)
      .WithNoValidation()
      .RunAsync()
      .ConfigureAwait(false);
  }

  private static async Task<string?> GetLinuxClipboardAsync()
  {
    if (ClipboardToolCache.HasPwsh)
    {
      CommandOutput commandOutput = await Shell.Builder("pwsh")
        .WithArguments("-NoProfile", "-Command", "Get-Clipboard")
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success && !string.IsNullOrEmpty(commandOutput.Stdout.TrimEnd('\r', '\n')))
        return commandOutput.Stdout.TrimEnd('\r', '\n');
    }

    if (ClipboardToolCache.HasPowershellExe)
    {
      CommandOutput commandOutput = await Shell.Builder("powershell.exe")
        .WithArguments("-NoProfile", "-Command", "Get-Clipboard")
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success && !string.IsNullOrEmpty(commandOutput.Stdout.TrimEnd('\r', '\n')))
        return commandOutput.Stdout.TrimEnd('\r', '\n');
    }

    if (ClipboardToolCache.HasXclip)
    {
      CommandOutput commandOutput = await Shell.Builder("xclip")
        .WithArguments("-selection", "clipboard", "-o")
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success)
        return commandOutput.Stdout;
    }

    if (ClipboardToolCache.HasXsel)
    {
      CommandOutput commandOutput = await Shell.Builder("xsel")
        .WithArguments("--clipboard", "--output")
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success)
        return commandOutput.Stdout;
    }

    return null;
  }

  private static async Task SetLinuxClipboardAsync(string text)
  {
    if (ClipboardToolCache.HasPwsh)
    {
      CommandOutput commandOutput = await Shell.Builder("pwsh")
        .WithArguments("-NoProfile", "-Command", "$input | Set-Clipboard")
        .WithStandardInput(text)
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success)
        return;
    }

    if (ClipboardToolCache.HasClipExe)
    {
      CommandOutput commandOutput = await Shell.Builder("clip.exe")
        .WithStandardInput(text)
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success)
        return;
    }

    if (ClipboardToolCache.HasXclip)
    {
      CommandOutput commandOutput = await Shell.Builder("xclip")
        .WithArguments("-selection", "clipboard")
        .WithStandardInput(text)
        .WithNoValidation()
        .CaptureAsync()
        .ConfigureAwait(false);
      if (commandOutput.Success)
        return;
    }

    if (ClipboardToolCache.HasXsel)
    {
      await Shell.Builder("xsel")
        .WithArguments("--clipboard", "--input")
        .WithStandardInput(text)
        .WithNoValidation()
        .RunAsync()
        .ConfigureAwait(false);
    }
  }

  private static class ClipboardToolCache
  {
    private static bool Initialized;
    private static bool PwshAvailable;
    private static bool PowershellExeAvailable;
    private static bool ClipExeAvailable;
    private static bool XclipAvailable;
    private static bool XselAvailable;

    public static bool HasPwsh { get { EnsureInitialized(); return PwshAvailable; } }
    public static bool HasPowershellExe { get { EnsureInitialized(); return PowershellExeAvailable; } }
    public static bool HasClipExe { get { EnsureInitialized(); return ClipExeAvailable; } }
    public static bool HasXclip { get { EnsureInitialized(); return XclipAvailable; } }
    public static bool HasXsel { get { EnsureInitialized(); return XselAvailable; } }

    private static void EnsureInitialized()
    {
      if (Initialized)
        return;

      if (OperatingSystem.IsLinux())
      {
        PwshAvailable = IsCommandAvailable("pwsh");
        PowershellExeAvailable = IsCommandAvailable("powershell.exe");
        ClipExeAvailable = IsCommandAvailable("clip.exe");
        XclipAvailable = IsCommandAvailable("xclip");
        XselAvailable = IsCommandAvailable("xsel");
      }

      Initialized = true;
    }

    private static bool IsCommandAvailable(string command)
    {
      CommandOutput commandOutput = Shell.Builder("which")
        .WithArguments(command)
        .WithNoValidation()
        .CaptureAsync()
        .GetAwaiter()
        .GetResult();

      return commandOutput.Success;
    }
  }
}
