#!/usr/bin/env -S dotnet --

#region Purpose
// Pins WindowsExeReplace.TryDeleteOldExecutable, which removes the renamed previous binary after self-install.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using global::DevCli;

[TestTag("DevCli")]
public class WindowsExeReplaceTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<WindowsExeReplaceTests>();

  public static async Task Deletes_existing_old_executable()
  {
    string path = Path.Combine(Path.GetTempPath(), $"dev-old-{Guid.NewGuid():N}.exe.old");
    await File.WriteAllTextAsync(path, "previous", CancellationToken.None).ConfigureAwait(false);

    try
    {
      WindowsExeReplace.TryDeleteOldExecutable(path).ShouldBeTrue();
      File.Exists(path).ShouldBeFalse();
    }
    finally
    {
      if (File.Exists(path))
      {
        File.Delete(path);
      }
    }

    await Task.CompletedTask;
  }

  public static async Task Absent_old_executable_is_success()
  {
    string path = Path.Combine(Path.GetTempPath(), $"dev-missing-{Guid.NewGuid():N}.exe.old");
    File.Exists(path).ShouldBeFalse();

    WindowsExeReplace.TryDeleteOldExecutable(path).ShouldBeTrue();

    await Task.CompletedTask;
  }
}

}
