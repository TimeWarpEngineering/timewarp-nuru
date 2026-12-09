#region Purpose
// Reasoned opt-out from TWA0023 (identifier ends with its type stem) for a name an outside
// contract fixes.
#endregion

#region Design
// TimeWarp.SourceGenerators matches the opt-out attribute by simple name, so this internal copy
// needs no package reference. The analyzer honors it only when the reason is non-empty.
// Uses: the capabilities catalog properties whose names are the serialized JSON member names of
// --capabilities and the search index, and NuruAppBuilder.Services, the obsolete guard that keeps
// the Microsoft.Extensions.Hosting builder name so a caller who types it is sent to ConfigureServices.
#endregion

namespace TimeWarp.Nuru;

[AttributeUsage(
  AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Parameter,
  AllowMultiple = false,
  Inherited = false)]
internal sealed class TypeStemIdentifierAttribute : Attribute
{
  public TypeStemIdentifierAttribute(string reason)
  {
    Reason = reason;
  }

  public string Reason { get; }
}
