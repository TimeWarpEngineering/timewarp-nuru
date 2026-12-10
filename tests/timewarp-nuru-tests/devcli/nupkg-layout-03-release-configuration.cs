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
      .Parameters(1, returnType => returnType.Void(), parameters => parameters.AddParameter().Type().String());
    BlobBuilder intCtorSigBlobBuilder = new();
    new BlobEncoder(intCtorSigBlobBuilder).MethodSignature(isInstanceMethod: true)
      .Parameters(1, returnType => returnType.Void(), parameters => parameters.AddParameter().Type().Int32());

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
      assemblyBuildInfo.Configuration.ShouldBe("Debug");
      assemblyBuildInfo.DebuggableFlags.ShouldBe(0x107);
      assemblyBuildInfo.IsOptimized.ShouldBeFalse();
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
