#region Purpose
// Short type names for service diagnostics (ServiceValidator partial).
#endregion

namespace TimeWarp.Nuru.Validation;

internal static partial class ServiceValidator
{
  private static string GetShortTypeName(string typeName)
  {
    string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(typeName);

    int genericIndex = normalized.IndexOf('<', StringComparison.Ordinal);
    if (genericIndex >= 0)
    {
      string beforeGeneric = normalized[..genericIndex];
      string genericPart = normalized[genericIndex..];
      int lastDot = beforeGeneric.LastIndexOf('.', StringComparison.Ordinal);
      return lastDot >= 0 ? beforeGeneric[(lastDot + 1)..] + genericPart : beforeGeneric + genericPart;
    }

    int lastDotIndex = normalized.LastIndexOf('.', StringComparison.Ordinal);
    return lastDotIndex >= 0 ? normalized[(lastDotIndex + 1)..] : normalized;
  }
}
