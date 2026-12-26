#region Purpose
// Package layout gate (kanban 461): verify a produced .nupkg actually contains
// its declared critical payload entries before CI uploads/publishes it.
// Exists because pack can silently produce hollow packages (evaluation-time
// wildcard globs — nuget.org TimeWarp.Nuru 3.0.0-beta.72 shipped without
// build/net10.0, breaking consumers with MSB4062 on clean restores). Tests
// exercise project references, never the packed nupkg — this gate is the only
// thing that looks inside the package.
//
// NuruRequiredPackageEntries (kanban 462) is the static required-payload list
// used by `dev workflow`. It must stay in sync with the explicit Pack="true"
// None items under build/ and analyzers/ in timewarp-nuru.csproj — the
// nupkg-layout-02-csproj-gate-parity test diffs those two sets. Do NOT parse
// the csproj on the release path; keep this array hand-maintained and
// fail-closed.
#endregion
#region Design
// Pure-ish: opens the zip read-only, compares entry names ordinally against a
// caller-supplied required list, returns the missing subset. No Terminal, no
// process execution — callers decide how loudly to fail (CI: abort the run).
//
// NuruRequiredPackageEntries mirrors the explicit Pack includes under build/ and analyzers/ plus
// the packed lib assembly; entry names are forward-slash zip paths compared ordinally.
//
// ReadPackedAssemblyBuildInfo feeds the gate that refuses to ship a Debug build. It copies the
// entry into memory and reads AssemblyConfiguration and Debuggable with
// System.Reflection.Metadata, so nothing is loaded into the process. The DisableOptimizations
// flag 0x100 decides IsOptimized; the legacy two-bool DebuggableAttribute form is also read.
//
// FindDebugAssemblies checks the actual entries promoted by release, including analyzers and
// bundled dependencies. Optimized third-party DLLs may omit AssemblyConfiguration (e.g.
// Microsoft.Extensions.Logging.Abstractions), so require positive evidence of Debug.
// Native dependencies such as Nuru.Search's e_sqlite3.dll have no CLR attributes.
//
// ResolvePublishedEntry: a PackagePath whose last segment names a file is used as is; any other
// PackagePath is a directory and gets the Include file name appended. A target-framework
// segment such as net11.0 counts as a directory, not a file name.
#endregion

namespace DevCli;

internal sealed record AssemblyBuildInfo(string Configuration, int DebuggableFlags, bool IsOptimized);

internal static partial class NupkgLayoutCheck
{
  private const int DisableOptimizationsFlag = 0x100;

  public static readonly string[] NuruRequiredPackageEntries =
  [
    "build/TimeWarp.Nuru.targets",
    "build/TimeWarp.Nuru.props",
    "buildTransitive/TimeWarp.Nuru.props",
    "build/net11.0/TimeWarp.Nuru.Build.dll",
    "build/net11.0/TimeWarp.Nuru.Analyzers.dll",
    "build/net11.0/ICSharpCode.Decompiler.dll",
    "build/net11.0/Microsoft.Build.Framework.dll",
    "build/net11.0/Microsoft.Build.Utilities.Core.dll",
    "build/net11.0/Microsoft.CodeAnalysis.dll",
    "build/net11.0/Microsoft.CodeAnalysis.CSharp.dll",
    "build/net11.0/Microsoft.NET.StringTools.dll",
    "build/net11.0/System.Configuration.ConfigurationManager.dll",
    "build/net11.0/System.Diagnostics.EventLog.dll",
    "build/net11.0/System.Security.Cryptography.ProtectedData.dll",
    "analyzers/dotnet/cs/TimeWarp.Nuru.Analyzers.dll",
    "analyzers/dotnet/cs/Microsoft.Extensions.Logging.Abstractions.dll",
    "analyzers/dotnet/cs/ICSharpCode.Decompiler.dll",
    "lib/net11.0/TimeWarp.Nuru.dll"
  ];

  public static IReadOnlyList<string> FindMissing(string nupkgPath, IReadOnlyList<string> requiredEntries)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(nupkgPath);
    ArgumentNullException.ThrowIfNull(requiredEntries);

    using System.IO.Compression.ZipArchive zipArchive = System.IO.Compression.ZipFile.OpenRead(nupkgPath);
    HashSet<string> entries = [with(StringComparer.Ordinal)];
    foreach (System.IO.Compression.ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
    {
      entries.Add(zipArchiveEntry.FullName);
    }

    List<string> missing = [];
    foreach (string required in requiredEntries)
    {
      if (!entries.Contains(required))
      {
        missing.Add(required);
      }
    }

    return missing;
  }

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

  public static IReadOnlyList<string> FindDebugAssemblies(IEnumerable<string> packagePaths)
  {
    ArgumentNullException.ThrowIfNull(packagePaths);

    List<string> failures = [];
    foreach (string packagePath in packagePaths)
    {
      using System.IO.Compression.ZipArchive zipArchive = System.IO.Compression.ZipFile.OpenRead(packagePath);
      foreach (System.IO.Compression.ZipArchiveEntry zipArchiveEntry in zipArchive.Entries)
      {
        if (!zipArchiveEntry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        AssemblyBuildInfo? assemblyBuildInfo = ReadPackedAssemblyBuildInfo(zipArchiveEntry);
        if (assemblyBuildInfo is null)
        {
          continue;
        }

        if (string.Equals(assemblyBuildInfo.Configuration, "Debug", StringComparison.OrdinalIgnoreCase) || !assemblyBuildInfo.IsOptimized)
        {
          failures.Add($"{Path.GetFileName(packagePath)}: {zipArchiveEntry.FullName} (Configuration='{assemblyBuildInfo.Configuration}', Debuggable flags=0x{assemblyBuildInfo.DebuggableFlags:X})");
        }
      }
    }

    return failures;
  }

  private static AssemblyBuildInfo? ReadPackedAssemblyBuildInfo(System.IO.Compression.ZipArchiveEntry zipArchiveEntry)
  {
    using MemoryStream memoryStream = new();
    using (Stream entryStream = zipArchiveEntry.Open())
    {
      entryStream.CopyTo(memoryStream);
    }

    memoryStream.Position = 0;
    return ReadAssemblyBuildInfo(memoryStream);
  }

  public static AssemblyBuildInfo? ReadAssemblyBuildInfo(Stream assemblyStream)
  {
    ArgumentNullException.ThrowIfNull(assemblyStream);

    using System.Reflection.PortableExecutable.PEReader peReader = new(assemblyStream, System.Reflection.PortableExecutable.PEStreamOptions.LeaveOpen);
    if (!peReader.HasMetadata)
    {
      return null;
    }

    System.Reflection.Metadata.MetadataReader metadataReader = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(peReader);
    string configuration = string.Empty;
    int debuggableFlags = 0;

    foreach (System.Reflection.Metadata.CustomAttributeHandle customAttributeHandle in metadataReader.GetAssemblyDefinition().GetCustomAttributes())
    {
      System.Reflection.Metadata.CustomAttribute customAttribute = metadataReader.GetCustomAttribute(customAttributeHandle);
      string? typeName = GetAttributeTypeName(metadataReader, customAttribute);
      if (typeName is null)
      {
        continue;
      }

      System.Reflection.Metadata.BlobReader blobReader = metadataReader.GetBlobReader(customAttribute.Value);
      if (typeName == "System.Reflection.AssemblyConfigurationAttribute")
      {
        blobReader.ReadUInt16();
        configuration = blobReader.ReadSerializedString() ?? string.Empty;
      }
      else if (typeName == "System.Diagnostics.DebuggableAttribute")
      {
        blobReader.ReadUInt16();
        if (blobReader.RemainingBytes >= 6)
        {
          debuggableFlags = blobReader.ReadInt32();
        }
        else
        {
          bool tracking = blobReader.ReadBoolean();
          bool optimizerDisabled = blobReader.ReadBoolean();
          debuggableFlags = (tracking ? 1 : 0) | (optimizerDisabled ? DisableOptimizationsFlag : 0);
        }
      }
    }

    return new AssemblyBuildInfo(configuration, debuggableFlags, (debuggableFlags & DisableOptimizationsFlag) == 0);
  }

  private static string? GetAttributeTypeName(System.Reflection.Metadata.MetadataReader metadataReader, System.Reflection.Metadata.CustomAttribute customAttribute)
  {
    System.Reflection.Metadata.EntityHandle parentEntityHandle;
    if (customAttribute.Constructor.Kind == System.Reflection.Metadata.HandleKind.MemberReference)
    {
      parentEntityHandle = metadataReader.GetMemberReference((System.Reflection.Metadata.MemberReferenceHandle)customAttribute.Constructor).Parent;
    }
    else if (customAttribute.Constructor.Kind == System.Reflection.Metadata.HandleKind.MethodDefinition)
    {
      parentEntityHandle = metadataReader.GetMethodDefinition((System.Reflection.Metadata.MethodDefinitionHandle)customAttribute.Constructor).GetDeclaringType();
    }
    else
    {
      return null;
    }

    if (parentEntityHandle.Kind == System.Reflection.Metadata.HandleKind.TypeReference)
    {
      System.Reflection.Metadata.TypeReference typeReference = metadataReader.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)parentEntityHandle);
      return $"{metadataReader.GetString(typeReference.Namespace)}.{metadataReader.GetString(typeReference.Name)}";
    }

    if (parentEntityHandle.Kind == System.Reflection.Metadata.HandleKind.TypeDefinition)
    {
      System.Reflection.Metadata.TypeDefinition typeDefinition = metadataReader.GetTypeDefinition((System.Reflection.Metadata.TypeDefinitionHandle)parentEntityHandle);
      return $"{metadataReader.GetString(typeDefinition.Namespace)}.{metadataReader.GetString(typeDefinition.Name)}";
    }

    return null;
  }

  public static string ResolvePublishedEntry(string include, string packagePath)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(include);
    ArgumentException.ThrowIfNullOrWhiteSpace(packagePath);

    string normalizedPath = packagePath.Replace('\\', '/').TrimEnd('/');
    string fileName = Path.GetFileName(include.Replace('\\', '/'));
    if (string.IsNullOrEmpty(fileName))
    {
      throw new ArgumentException("Include must end with a file name.", nameof(include));
    }

    string lastSegment = normalizedPath.Split('/').Last();
    if (PackagePathNamesFile(lastSegment))
    {
      return normalizedPath;
    }

    return $"{normalizedPath}/{fileName}";
  }

  private static bool PackagePathNamesFile(string lastSegment) =>
    lastSegment.Contains('.', StringComparison.Ordinal)
    && !TfmSegmentRegex().IsMatch(lastSegment);

  [System.Text.RegularExpressions.GeneratedRegex(
    @"^net\d+(\.\d+)*$",
    System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant)]
  private static partial System.Text.RegularExpressions.Regex TfmSegmentRegex();
}
