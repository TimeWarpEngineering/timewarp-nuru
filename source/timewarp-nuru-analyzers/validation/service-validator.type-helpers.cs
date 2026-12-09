#region Purpose
// Type name normalization and registration lookup helpers (ServiceValidator partial).
#endregion

namespace TimeWarp.Nuru.Validation;

internal static partial class ServiceValidator
{
  private static bool IsServiceRegistered(string typeName, HashSet<string> registeredServices)
  {
    return registeredServices.Contains(typeName)
        || registeredServices.Contains(NormalizeTypeName(typeName));
  }

  private static string NormalizeTypeName(string typeName)
  {
    return typeName.StartsWith("global::", StringComparison.Ordinal)
      ? typeName[8..]
      : typeName;
  }

  private static bool IsOptionsType(string typeName)
  {
    return typeName.Contains("IOptions<", StringComparison.Ordinal)
        || typeName.Contains("IOptionsSnapshot<", StringComparison.Ordinal)
        || typeName.Contains("IOptionsMonitor<", StringComparison.Ordinal);
  }

  private static bool IsBoundOptionsType(string typeName)
  {
    string normalized = NormalizeTypeName(typeName);
    return normalized.StartsWith("Microsoft.Extensions.Options.IOptions<", StringComparison.Ordinal)
        || normalized.StartsWith("IOptions<", StringComparison.Ordinal);
  }

  private static string GetShortTypeName(string typeName)
  {
    string normalized = NormalizeTypeName(typeName);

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
