#region Purpose
// Decompile referenced AddX method bodies from the implementation DLL (lib/), cached by (MVID, token).
#endregion

#region Design
// Declaration IDs encode the declaring type, method name, generic arity and parameter types.
// Tokens are local to a module, so both the body check and cache must use the matched lib token.
// Roslyn compilations bind against NuGet ref/ stubs whose bodies are throw-null. A "successful"
// decompile of that is garbage, so we resolve lib/ before ILSpy runs. No real body, metadata-only,
// or throw-null IL → treat as cannot-decompile (NURU052). Cache is process-wide for agent rebuild loops.
// File I/O is required to open PE images of compilation references; that is the point of this type.
// lib/ fallback ranks TFMs by closeness to the compile stub (then compilation TFM), not path order.
// - The 4-digit TFM ranking packs a TFM like net462 as major 4, minor 62; lib/ candidates newer than the
//   compile stub are a last resort, nearest-higher first.
// - A method body that is only `ret`, or `ldnull; throw` (the ref-assembly stub shape), is treated as not
//   decompilable.
// - The RS1035, RS1036 and CA1031 suppressions are deliberate: PE image reads need file I/O, and a decompile
//   failure must not throw into the generator host.
#endregion

#pragma warning disable RS1035 // Analyzer may not use banned APIs — PE open / lib-vs-ref resolution
#pragma warning disable RS1036 // Analyzers should not do file I/O — same reason
#pragma warning disable CA1031 // Fail-closed decompile must not throw into the generator host

namespace TimeWarp.Nuru.Generators;

internal static class ReferencedMethodDecompiler
{
  private static readonly ConcurrentDictionary<(Guid Mvid, int Token), CachedDecompile> Cache = new();
  private static readonly object DecompileGate = new();

  internal sealed record CachedDecompile(bool Success, string? Source);

  internal static CachedDecompile Decompile(IMethodSymbol methodSymbol, Compilation compilation)
  {
    ArgumentNullException.ThrowIfNull(methodSymbol);
    ArgumentNullException.ThrowIfNull(compilation);

    IMethodSymbol definitionMethodSymbol = (methodSymbol.ReducedFrom ?? methodSymbol).OriginalDefinition;
    if (ResolveImplementation(compilation, definitionMethodSymbol) is not (string implementationPath, int token))
      return new CachedDecompile(false, null);

    Guid? mvid = TryReadMvid(implementationPath);
    if (mvid is null)
      return new CachedDecompile(false, null);

    (Guid Mvid, int Token) cacheKey = (mvid.Value, token);
    if (Cache.TryGetValue(cacheKey, out CachedDecompile? cachedDecompile))
      return cachedDecompile;

    CachedDecompile producedCachedDecompile = DecompileUncached(implementationPath, token, compilation);
    return Cache.GetOrAdd(cacheKey, producedCachedDecompile);
  }

  private static CachedDecompile DecompileUncached(string implementationPath, int token, Compilation compilation)
  {
    if (HasNoRealBody(implementationPath, token))
      return new CachedDecompile(false, null);

    lock (DecompileGate)
    {
      try
      {
        UniversalAssemblyResolver universalAssemblyResolver = new(
          implementationPath,
          throwOnError: false,
          targetFramework: null);

        foreach (PortableExecutableReference pePortableExecutableReference in compilation.References.OfType<PortableExecutableReference>())
        {
          if (string.IsNullOrEmpty(pePortableExecutableReference.FilePath))
            continue;

          string? directory = Path.GetDirectoryName(pePortableExecutableReference.FilePath);
          if (directory is not null)
            universalAssemblyResolver.AddSearchDirectory(directory);
        }

        DecompilerSettings decompilerSettings = new()
        {
          ThrowOnAssemblyResolveErrors = false,
          UsingDeclarations = false,
          ShowXmlDocumentation = false,
          UseDebugSymbols = false
        };

        CSharpDecompiler cSharpDecompiler = new(implementationPath, universalAssemblyResolver, decompilerSettings);
        EntityHandle entityHandle = MetadataTokens.EntityHandle(token);
        string source = cSharpDecompiler.DecompileAsString(entityHandle);
        if (string.IsNullOrWhiteSpace(source) || LooksLikeStubBody(source))
          return new CachedDecompile(false, null);

        return new CachedDecompile(true, source);
      }
      catch (Exception)
      {
        return new CachedDecompile(false, null);
      }
    }
  }

  private static (string Path, int Token)? ResolveImplementation(Compilation compilation, IMethodSymbol methodSymbol)
  {
    if (methodSymbol.MetadataToken == 0
        || compilation.GetMetadataReference(methodSymbol.ContainingAssembly) is not PortableExecutableReference stubPortableExecutableReference
        || string.IsNullOrEmpty(stubPortableExecutableReference.FilePath))
    {
      return null;
    }

    string path = stubPortableExecutableReference.FilePath;
    if (!IsReferenceAssemblyPath(path) && !HasReferenceAssemblyAttribute(path))
      return (path, methodSymbol.MetadataToken);

    string? declarationId = methodSymbol.GetDocumentationCommentId();
    if (declarationId is null)
      return null;

    return FindLibSibling(stubPortableExecutableReference, compilation, declarationId);
  }

  private static int? MatchImplementationToken
  (
    string path,
    PortableExecutableReference stubPortableExecutableReference,
    Compilation compilation,
    string declarationId
  )
  {
    try
    {
      PortableExecutableReference libPortableExecutableReference = MetadataReference.CreateFromFile(path);
      Compilation implementationCompilation = compilation.ReplaceReference(stubPortableExecutableReference, libPortableExecutableReference);
      if (implementationCompilation.GetAssemblyOrModuleSymbol(libPortableExecutableReference) is not IAssemblySymbol assemblySymbol)
        return null;

      IMethodSymbol? matchedMethodSymbol = DocumentationCommentId.GetSymbolsForDeclarationId(declarationId, implementationCompilation)
        .OfType<IMethodSymbol>()
        .SingleOrDefault(methodSymbol => SymbolEqualityComparer.Default.Equals(methodSymbol.ContainingAssembly, assemblySymbol));
      return matchedMethodSymbol?.MetadataToken;
    }
    catch (Exception)
    {
      return null;
    }
  }

  private static bool IsReferenceAssemblyPath(string path)
  {
    string normalized = path.Replace('\\', '/');
    return normalized.Contains("/ref/", StringComparison.OrdinalIgnoreCase);
  }

  private static (string Path, int Token)? FindLibSibling(PortableExecutableReference stubPortableExecutableReference, Compilation compilation, string declarationId)
  {
    string? tfmDirectory = Path.GetDirectoryName(stubPortableExecutableReference.FilePath);
    string? refDirectory = tfmDirectory is null ? null : Path.GetDirectoryName(tfmDirectory);
    string? packageRoot = refDirectory is null ? null : Path.GetDirectoryName(refDirectory);
    if (tfmDirectory is null || refDirectory is null || packageRoot is null)
      return null;

    if (!string.Equals(Path.GetFileName(refDirectory), "ref", StringComparison.OrdinalIgnoreCase))
      return null;

    string? fileName = Path.GetFileName(stubPortableExecutableReference.FilePath);
    if (string.IsNullOrEmpty(fileName))
      return null;

    string libRoot = Path.Combine(packageRoot, "lib");
    if (!Directory.Exists(libRoot))
      return null;

    string stubTfm = Path.GetFileName(tfmDirectory);
    string sameTfm = Path.Combine(libRoot, stubTfm, fileName);
    if (File.Exists(sameTfm) && MatchImplementationToken(sameTfm, stubPortableExecutableReference, compilation, declarationId) is int sameToken
        && !HasNoRealBody(sameTfm, sameToken))
    {
      return (sameTfm, sameToken);
    }

    string[] matches = Directory.GetFiles(libRoot, fileName, SearchOption.AllDirectories);
    if (matches.Length == 0)
      return null;

    string? compilationTfm = GetCompilationTargetFrameworkMoniker(compilation);
    string targetTfm = TryParseTfm(stubTfm) is not null
      ? stubTfm
      : compilationTfm ?? stubTfm;

    foreach (string candidate in matches.OrderBy(path => RankLibCandidate(path, targetTfm)))
    {
      if (string.Equals(candidate, sameTfm, StringComparison.OrdinalIgnoreCase))
        continue;

      if (MatchImplementationToken(candidate, stubPortableExecutableReference, compilation, declarationId) is int token
          && !HasNoRealBody(candidate, token))
      {
        return (candidate, token);
      }
    }

    return null;
  }

  private static int RankLibCandidate(string libraryPath, string targetTfm)
  {
    string? folder = Path.GetDirectoryName(libraryPath);
    string candidateTfm = folder is null ? string.Empty : Path.GetFileName(folder);
    ParsedTfm? targetParsedTfm = TryParseTfm(targetTfm);
    ParsedTfm? candidateParsedTfm = TryParseTfm(candidateTfm);
    if (targetParsedTfm is null || candidateParsedTfm is null)
      return int.MaxValue;

    int targetRank = FrameworkRank(targetParsedTfm.Value);
    int candidateRank = FrameworkRank(candidateParsedTfm.Value);
    if (candidateRank <= targetRank)
      return targetRank - candidateRank;

    return 10_000 + (candidateRank - targetRank);
  }

  private static int FrameworkRank(ParsedTfm parsedTfm)
  {
    return parsedTfm.Family switch
    {
      "netstandard" => (parsedTfm.Major * 100) + parsedTfm.Minor,
      "netcoreapp" => 1000 + (parsedTfm.Major * 100) + parsedTfm.Minor,
      "net" => 2000 + (parsedTfm.Major * 100) + parsedTfm.Minor,
      "netfx" => 500 + (parsedTfm.Major * 100) + parsedTfm.Minor,
      _ => 0
    };
  }

  private static ParsedTfm? TryParseTfm(string folderName)
  {
    if (string.IsNullOrEmpty(folderName))
      return null;

    string name = folderName;
    int dash = name.IndexOf('-', StringComparison.Ordinal);
    if (dash >= 0)
      name = name[..dash];

    if (name.StartsWith("netstandard", StringComparison.OrdinalIgnoreCase))
      return ParseDottedVersion("netstandard", name["netstandard".Length..]);

    if (name.StartsWith("netcoreapp", StringComparison.OrdinalIgnoreCase))
      return ParseDottedVersion("netcoreapp", name["netcoreapp".Length..]);

    if (name.StartsWith("net", StringComparison.OrdinalIgnoreCase) && name.Length > 3 && char.IsDigit(name[3]))
    {
      string rest = name[3..];
      if (rest.Contains('.', StringComparison.Ordinal))
        return ParseDottedVersion("net", rest);

      return ParseNetFrameworkVersion(rest);
    }

    return null;
  }

  private static ParsedTfm? ParseDottedVersion(string family, string versionText)
  {
    string[] parts = versionText.Split('.');
    if (parts.Length < 1
        || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int major))
    {
      return null;
    }

    int minor = 0;
    if (parts.Length > 1)
      _ = int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out minor);

    return new ParsedTfm(family, major, minor);
  }

  private static ParsedTfm? ParseNetFrameworkVersion(string compact)
  {
    if (compact.Length < 2
        || !int.TryParse(compact, NumberStyles.Integer, CultureInfo.InvariantCulture, out int packed))
    {
      return null;
    }

    int major = packed / 100;
    int minor = packed % 100;
    if (major == 0 && compact.Length >= 2)
    {
      major = packed / 10;
      minor = packed % 10;
    }

    return new ParsedTfm("netfx", major, minor);
  }

  private static string? GetCompilationTargetFrameworkMoniker(Compilation compilation)
  {
    foreach (AttributeData attributeData in compilation.Assembly.GetAttributes())
    {
      if (attributeData.AttributeClass?.Name != "TargetFrameworkAttribute")
        continue;

      if (attributeData.ConstructorArguments.Length == 0)
        continue;

      if (attributeData.ConstructorArguments[0].Value is not string frameworkName)
        continue;

      return FrameworkDisplayNameToTfm(frameworkName);
    }

    return null;
  }

  private static string? FrameworkDisplayNameToTfm(string frameworkName)
  {
    const string NetCorePrefix = ".NETCoreApp,Version=v";
    const string NetStandardPrefix = ".NETStandard,Version=v";
    const string NetFrameworkPrefix = ".NETFramework,Version=v";

    if (frameworkName.StartsWith(NetCorePrefix, StringComparison.OrdinalIgnoreCase))
    {
      string version = frameworkName[NetCorePrefix.Length..];
      string parseText = version.Contains('.', StringComparison.Ordinal) ? version : version + ".0";
      if (Version.TryParse(parseText, out Version? parsedVersion) && parsedVersion.Major >= 5)
        return "net" + version;

      return "netcoreapp" + version;
    }

    if (frameworkName.StartsWith(NetStandardPrefix, StringComparison.OrdinalIgnoreCase))
      return "netstandard" + frameworkName[NetStandardPrefix.Length..];

    if (frameworkName.StartsWith(NetFrameworkPrefix, StringComparison.OrdinalIgnoreCase))
      return "net" + frameworkName[NetFrameworkPrefix.Length..].Replace(".", "", StringComparison.Ordinal);

    return null;
  }

  private readonly record struct ParsedTfm(string Family, int Major, int Minor);

  private static bool HasReferenceAssemblyAttribute(string path)
  {
    try
    {
      using FileStream fileStream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      using PEReader peReader = new(fileStream, PEStreamOptions.PrefetchMetadata);
      if (!peReader.HasMetadata)
        return false;

      MetadataReader metadataReader = peReader.GetMetadataReader();
      foreach (CustomAttributeHandle customAttributeHandle in metadataReader.CustomAttributes)
      {
        CustomAttribute customAttribute = metadataReader.GetCustomAttribute(customAttributeHandle);
        if (customAttribute.Constructor.Kind is not (HandleKind.MemberReference or HandleKind.MethodDefinition))
          continue;

        string name = GetAttributeTypeName(metadataReader, customAttribute.Constructor);
        if (string.Equals(name, "ReferenceAssemblyAttribute", StringComparison.Ordinal))
          return true;
      }

      return false;
    }
    catch (Exception)
    {
      return false;
    }
  }

  private static string GetAttributeTypeName(MetadataReader metadataReader, EntityHandle constructorEntityHandle)
  {
    EntityHandle typeEntityHandle = constructorEntityHandle.Kind switch
    {
      HandleKind.MethodDefinition => metadataReader.GetMethodDefinition((MethodDefinitionHandle)constructorEntityHandle).GetDeclaringType(),
      HandleKind.MemberReference => metadataReader.GetMemberReference((MemberReferenceHandle)constructorEntityHandle).Parent,
      _ => default
    };

    if (typeEntityHandle.Kind == HandleKind.TypeReference)
    {
      TypeReference typeReference = metadataReader.GetTypeReference((TypeReferenceHandle)typeEntityHandle);
      return metadataReader.GetString(typeReference.Name);
    }

    if (typeEntityHandle.Kind == HandleKind.TypeDefinition)
    {
      TypeDefinition typeDefinition = metadataReader.GetTypeDefinition((TypeDefinitionHandle)typeEntityHandle);
      return metadataReader.GetString(typeDefinition.Name);
    }

    return string.Empty;
  }

  private static Guid? TryReadMvid(string path)
  {
    try
    {
      using FileStream fileStream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      using PEReader peReader = new(fileStream, PEStreamOptions.PrefetchMetadata);
      if (!peReader.HasMetadata)
        return null;

      MetadataReader metadataReader = peReader.GetMetadataReader();
      return metadataReader.GetGuid(metadataReader.GetModuleDefinition().Mvid);
    }
    catch (Exception)
    {
      return null;
    }
  }

  private static bool HasNoRealBody(string path, int token)
  {
    try
    {
      using FileStream fileStream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      using PEReader peReader = new(fileStream, PEStreamOptions.PrefetchEntireImage);
      if (!peReader.HasMetadata)
        return true;

      MetadataReader metadataReader = peReader.GetMetadataReader();
      EntityHandle entityHandle = MetadataTokens.EntityHandle(token);
      if (entityHandle.Kind != HandleKind.MethodDefinition)
        return true;

      MethodDefinition methodDefinition = metadataReader.GetMethodDefinition((MethodDefinitionHandle)entityHandle);
      int relativeVirtualAddress = methodDefinition.RelativeVirtualAddress;
      if (relativeVirtualAddress == 0)
        return true;

      MethodBodyBlock methodBodyBlock = peReader.GetMethodBody(relativeVirtualAddress);
      BlobReader ilBlobReader = methodBodyBlock.GetILReader();
      int length = ilBlobReader.RemainingBytes;
      if (length == 0)
        return true;

      if (length == 1 && ilBlobReader.ReadByte() == 0x2A)
        return true;

      if (length == 2)
      {
        byte first = ilBlobReader.ReadByte();
        byte second = ilBlobReader.ReadByte();
        if (first == 0x14 && second == 0x7A)
          return true;
      }

      return false;
    }
    catch (Exception)
    {
      return true;
    }
  }

  private static bool LooksLikeStubBody(string source)
  {
    string trimmed = source.Replace("\r", "", StringComparison.Ordinal);
    return trimmed.Contains("throw null;", StringComparison.Ordinal)
        || trimmed.Contains("throw new System.NotSupportedException", StringComparison.Ordinal)
        || trimmed.Contains("throw new global::System.NotSupportedException", StringComparison.Ordinal);
  }
}
