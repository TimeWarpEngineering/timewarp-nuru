#region Purpose
// Verify the Nuru package payload and read build metadata for a required managed entry.
#endregion
#region Design
// NuruRequiredPackageEntries (kanban 462) is the static required-payload list
// used by `dev workflow`. It must stay in sync with the explicit Pack="true"
// None items under build/ and analyzers/ in timewarp-nuru.csproj — the
// nupkg-layout-02-csproj-gate-parity test diffs those two sets. Do NOT parse
// the csproj on the release path; keep this array hand-maintained and
// fail-closed.
#endregion

namespace DevCli;

internal static partial class NupkgLayoutCheck
{
  public static readonly string[] NuruRequiredPackageEntries =
  [
    "build/TimeWarp.Nuru.targets",
    "build/TimeWarp.Nuru.props",
    "buildTransitive/TimeWarp.Nuru.props",
    "build/net11.0/TimeWarp.Nuru.Build.dll",
    "build/net11.0/TimeWarp.Nuru.Analyzers.dll",
    "build/net11.0/ICSharpCode.Decompiler.dll",
    "analyzers/dotnet/cs/TimeWarp.Nuru.Analyzers.dll",
    "analyzers/dotnet/cs/ICSharpCode.Decompiler.dll",
    "lib/net11.0/TimeWarp.Nuru.dll"
  ];

  public static AssemblyBuildInfo ReadPackedAssemblyBuildInfo(string nupkgPath, string entryName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(nupkgPath);
    ArgumentException.ThrowIfNullOrWhiteSpace(entryName);

    using System.IO.Compression.ZipArchive zipArchive = System.IO.Compression.ZipFile.OpenRead(nupkgPath);
    System.IO.Compression.ZipArchiveEntry zipArchiveEntry = zipArchive.GetEntry(entryName)
      ?? throw new FileNotFoundException($"Entry '{entryName}' not found in {nupkgPath}.");

    return ReadPackedAssemblyBuildInfo(zipArchiveEntry)
      ?? throw new BadImageFormatException($"Expected a managed assembly in {nupkgPath}: {entryName}.");
  }
}
