#region Purpose
// Extracts assembly metadata (version, commit info) from compilation at compile time.
// This enables --capabilities to include version info without runtime reflection.
#endregion

#region Design
// - AssemblyInformationalVersionAttribute is the preferred version source and may carry a +commit suffix;
//   AssemblyVersion is the fallback.
// - Commit hash and date come from AssemblyMetadataAttribute entries written by TimeWarp.Build.Tasks, and may
//   be null.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class AssemblyMetadataExtractor
{
  public static AssemblyMetadata Extract(Compilation compilation)
  {
    IAssemblySymbol assemblySymbol = compilation.Assembly;

    string? version = null;
    string? commitHash = null;
    string? commitDate = null;

    foreach (AttributeData attributeData in assemblySymbol.GetAttributes())
    {
      string? attrName = attributeData.AttributeClass?.Name;

      if (attrName == "AssemblyInformationalVersionAttribute" &&
          attributeData.ConstructorArguments.Length > 0)
      {
        version = attributeData.ConstructorArguments[0].Value as string;
      }
      else if (attrName == "AssemblyMetadataAttribute" &&
               attributeData.ConstructorArguments.Length >= 2)
      {
        string? key = attributeData.ConstructorArguments[0].Value as string;
        string? value = attributeData.ConstructorArguments[1].Value as string;

        if (key == "CommitHash")
          commitHash = value;
        else if (key == "CommitDate")
          commitDate = value;
      }
    }

    version ??= assemblySymbol.Identity.Version.ToString();

    return new AssemblyMetadata(version, commitHash, commitDate);
  }
}

internal sealed record AssemblyMetadata(
  string? Version,
  string? CommitHash,
  string? CommitDate);
