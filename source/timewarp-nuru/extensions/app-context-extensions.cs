#region Purpose
// Extension members exposing the entry-point file path that `dotnet run file.cs` sets in AppContext.
#endregion

#region Design
// Uses C# extension members on AppContext (not extension methods) so call sites read as
// AppContext.EntryPointFilePath(). The values exist only while `dotnet run file.cs` runs; publish
// and pack do not set them, which is why Path.EntryPointFilePath() (PathExtensions) exists as the
// fallback. The AppContext members return null when the data is absent rather than throwing.
// - Backed by the AppContext data keys EntryPointFilePath and EntryPointFileDirectoryPath, which
//   `dotnet run file.cs` sets as runtime host configuration. They are virtual only and are not kept
//   after the file is converted to a project.
#endregion

namespace TimeWarp.Nuru;

public static class AppContextExtensions
{
  extension(AppContext)
  {
    public static string? EntryPointFilePath() =>
      AppContext.GetData("EntryPointFilePath") as string;

    public static string? EntryPointFileDirectoryPath() =>
      AppContext.GetData("EntryPointFileDirectoryPath") as string;
  }
}
