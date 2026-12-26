#!/usr/bin/env -S dotnet --

#region Purpose
// Pins that packed assemblies are Release builds, via assembly metadata inspection of the nupkg contents.
#endregion

#region Design
// - Published betas once shipped Debug assemblies; the helper must read the AssemblyConfiguration and Debuggable flags
//   from a packed assembly.
// - Fixtures are emitted in memory so the test does not depend on how the repo was last built. They are hand-built with
//   MetadataBuilder because the multi-mode test assembly is AOT-compatible, so Reflection.Emit
//   (PersistedAssemblyBuilder) is unavailable.
// - The native fixture clears the CLR data directory (entry 14 in the PE32 optional header).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.DevCli
{

using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using global::DevCli;

[TestTag("DevCli")]
public class NupkgLayoutReleaseConfigurationTests
{
  private const string EntryName = "lib/net11.0/TimeWarp.Nuru.dll";

  [ModuleInitializer]
  internal static void Register() => RegisterTests<NupkgLayoutReleaseConfigurationTests>();

  private static byte[] EmitAssembly(string configuration, int debuggableFlags)
  {
    MetadataBuilder metadataBuilder = new();
    metadataBuilder.AddModule(0, metadataBuilder.GetOrAddString("ConfigFixture.dll"), metadataBuilder.GetOrAddGuid(Guid.NewGuid()), default, default);
    AssemblyDefinitionHandle assemblyDefinitionHandle = metadataBuilder.AddAssembly(
      metadataBuilder.GetOrAddString("ConfigFixture"), new Version(1, 0, 0, 0), default, default, 0, AssemblyHashAlgorithm.None);
    AssemblyReferenceHandle runtimeRefAssemblyReferenceHandle = metadataBuilder.AddAssemblyReference(
      metadataBuilder.GetOrAddString("System.Runtime"), new Version(10, 0, 0, 0), default, default, 0, default);

    metadataBuilder.AddTypeDefinition(
      default, default, metadataBuilder.GetOrAddString("<Module>"), default,
      MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));

    TypeReferenceHandle configTypeReferenceHandle = metadataBuilder.AddTypeReference(
      runtimeRefAssemblyReferenceHandle, metadataBuilder.GetOrAddString("System.Reflection"), metadataBuilder.GetOrAddString("AssemblyConfigurationAttribute"));
    TypeReferenceHandle debuggableTypeReferenceHandle = metadataBuilder.AddTypeReference(
      runtimeRefAssemblyReferenceHandle, metadataBuilder.GetOrAddString("System.Diagnostics"), metadataBuilder.GetOrAddString("DebuggableAttribute"));

    BlobBuilder stringCtorSigBlobBuilder = new();
    new BlobEncoder(stringCtorSigBlobBuilder).MethodSignature(isInstanceMethod: true)
      .Parameters(1, returnTypeEncoder => returnTypeEncoder.Void(), parametersEncoder => parametersEncoder.AddParameter().Type().String());
    BlobBuilder intCtorSigBlobBuilder = new();
    new BlobEncoder(intCtorSigBlobBuilder).MethodSignature(isInstanceMethod: true)
      .Parameters(1, returnTypeEncoder => returnTypeEncoder.Void(), parametersEncoder => parametersEncoder.AddParameter().Type().Int32());

    MemberReferenceHandle configCtorMemberReferenceHandle = metadataBuilder.AddMemberReference(configTypeReferenceHandle, metadataBuilder.GetOrAddString(".ctor"), metadataBuilder.GetOrAddBlob(stringCtorSigBlobBuilder));
    MemberReferenceHandle debuggableCtorMemberReferenceHandle = metadataBuilder.AddMemberReference(debuggableTypeReferenceHandle, metadataBuilder.GetOrAddString(".ctor"), metadataBuilder.GetOrAddBlob(intCtorSigBlobBuilder));

    BlobBuilder configBlobBuilder = new();
    configBlobBuilder.WriteUInt16(1);
    configBlobBuilder.WriteSerializedString(configuration);
    configBlobBuilder.WriteUInt16(0);
    metadataBuilder.AddCustomAttribute(assemblyDefinitionHandle, configCtorMemberReferenceHandle, metadataBuilder.GetOrAddBlob(configBlobBuilder));

    BlobBuilder debuggableBlobBuilder = new();
    debuggableBlobBuilder.WriteUInt16(1);
    debuggableBlobBuilder.WriteInt32(debuggableFlags);
    debuggableBlobBuilder.WriteUInt16(0);
    metadataBuilder.AddCustomAttribute(assemblyDefinitionHandle, debuggableCtorMemberReferenceHandle, metadataBuilder.GetOrAddBlob(debuggableBlobBuilder));

    ManagedPEBuilder managedPEBuilder = new(
      PEHeaderBuilder.CreateLibraryHeader(), new MetadataRootBuilder(metadataBuilder), new BlobBuilder());
    BlobBuilder peBlobBuilder = new();
    managedPEBuilder.Serialize(peBlobBuilder);
    return peBlobBuilder.ToArray();
  }

  private static string MakeNupkg(byte[] assemblyBytes)
  {
    string dir = Directory.CreateTempSubdirectory("nupkg-config-test-").FullName;
    string path = Path.Combine(dir, "test.nupkg");
    using (ZipArchive zipArchive = ZipFile.Open(path, ZipArchiveMode.Create))
    {
      ZipArchiveEntry zipArchiveEntry = zipArchive.CreateEntry(EntryName);
      using Stream entryStream = zipArchiveEntry.Open();
      entryStream.Write(assemblyBytes);
    }

    return path;
  }

  public static async Task Release_assembly_is_reported_optimized()
  {
    string nupkg = MakeNupkg(EmitAssembly("Release", 0x2));
    try
    {
      AssemblyBuildInfo assemblyBuildInfo = NupkgLayoutCheck.ReadPackedAssemblyBuildInfo(nupkg, EntryName);
      NupkgLayoutCheck.FindDebugAssemblies([nupkg]).Count.ShouldBe(0);
      assemblyBuildInfo.Configuration.ShouldBe("Release");
      assemblyBuildInfo.DebuggableFlags.ShouldBe(0x2);
      assemblyBuildInfo.IsOptimized.ShouldBeTrue();
    }
    finally { Directory.Delete(Path.GetDirectoryName(nupkg)!, recursive: true); }

    await Task.CompletedTask;
  }

  public static async Task Debug_assembly_is_reported_unoptimized()
  {
    string nupkg = MakeNupkg(EmitAssembly("Debug", 0x107));
    try
    {
      AssemblyBuildInfo assemblyBuildInfo = NupkgLayoutCheck.ReadPackedAssemblyBuildInfo(nupkg, EntryName);
      NupkgLayoutCheck.FindDebugAssemblies([nupkg]).Single().ShouldContain($"test.nupkg: {EntryName}");
      assemblyBuildInfo.Configuration.ShouldBe("Debug");
      assemblyBuildInfo.DebuggableFlags.ShouldBe(0x107);
      assemblyBuildInfo.IsOptimized.ShouldBeFalse();
    }
    finally { Directory.Delete(Path.GetDirectoryName(nupkg)!, recursive: true); }

    await Task.CompletedTask;
  }

  public static async Task Release_gate_checks_analyzers_and_build_dependencies_in_later_packages()
  {
    string first = MakeNupkg(EmitAssembly("Release", 2));
    string second = MakeNupkg(EmitAssembly("Release", 2));
    try
    {
      using (ZipArchive zipArchive = ZipFile.Open(second, ZipArchiveMode.Update))
      {
        using (Stream dependencyStream = zipArchive.CreateEntry("build/Dependency.dll").Open())
        {
          dependencyStream.Write(EmitAssembly("", 2));
        }

        using (Stream analyzerStream = zipArchive.CreateEntry("analyzers/dotnet/cs/Analyzer.DLL").Open())
        {
          analyzerStream.Write(EmitAssembly("Debug", 2));
        }

        using Stream toolStream = zipArchive.CreateEntry("tools/Tool.dll").Open();
        toolStream.Write(EmitAssembly("Release", 0x100));
      }

      IReadOnlyList<string> failures = NupkgLayoutCheck.FindDebugAssemblies([first, second]);
      failures.Count.ShouldBe(2);
      failures[0].ShouldContain("test.nupkg: analyzers/dotnet/cs/Analyzer.DLL");
      failures[1].ShouldContain("test.nupkg: tools/Tool.dll");
    }
    finally
    {
      Directory.Delete(Path.GetDirectoryName(first)!, recursive: true);
      Directory.Delete(Path.GetDirectoryName(second)!, recursive: true);
    }

    await Task.CompletedTask;
  }

  public static async Task Native_dependency_has_no_managed_debug_configuration()
  {
    byte[] nativeImage = EmitAssembly("Debug", 0x107);
    using MemoryStream memoryStream = new(nativeImage);
    using PEReader peReader = new(memoryStream);
    Array.Clear(nativeImage, peReader.PEHeaders.PEHeaderStartOffset + 96 + (14 * 8), 8);

    string nupkg = MakeNupkg(nativeImage);
    try
    {
      NupkgLayoutCheck.FindDebugAssemblies([nupkg]).Count.ShouldBe(0);
      Should.Throw<BadImageFormatException>(() => NupkgLayoutCheck.ReadPackedAssemblyBuildInfo(nupkg, EntryName));
    }
    finally { Directory.Delete(Path.GetDirectoryName(nupkg)!, recursive: true); }

    await Task.CompletedTask;
  }

  public static async Task Missing_entry_throws()
  {
    string nupkg = MakeNupkg(EmitAssembly("Release", 0));
    try
    {
      Should.Throw<FileNotFoundException>(() => NupkgLayoutCheck.ReadPackedAssemblyBuildInfo(nupkg, "lib/net11.0/Other.dll"));
    }
    finally { Directory.Delete(Path.GetDirectoryName(nupkg)!, recursive: true); }

    await Task.CompletedTask;
  }
}

}
