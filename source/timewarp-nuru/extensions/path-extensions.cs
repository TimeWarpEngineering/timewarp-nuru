#region Purpose
// Path extension members that capture the entry-point file via CallerFilePath when AppContext data is
// absent.
#endregion

#region Design
// CallerFilePath is resolved by the compiler at the call site, so the path is baked in at build
// time and is available when AppContext data is not (publish, pack, compiled executables). It
// therefore reflects the build machine's path, not the running machine's.
// EntryPointImpl is a private helper because CallerFilePath only works on an optional parameter,
// and the public members must stay parameterless.
// - EntryPointFileDirectoryPath returns an empty string when the directory cannot be determined.
#endregion

namespace TimeWarp.Nuru;

public static class PathExtensions
{
  extension(Path)
  {
    public static string EntryPointFilePath() => EntryPointImpl();

    public static string EntryPointFileDirectoryPath() =>
      Path.GetDirectoryName(EntryPointImpl()) ?? "";

    private static string EntryPointImpl([System.Runtime.CompilerServices.CallerFilePath] string filePath = "")
      => filePath;
  }
}
