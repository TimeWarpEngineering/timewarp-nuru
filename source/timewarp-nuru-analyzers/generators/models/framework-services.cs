#region Purpose
// Registry of framework service types the NuruApp runtime always provides, so they need no registration.
#endregion

#region Design
// - Framework services (IConfiguration, ILogger, ITerminal, NuruApp, CancellationToken, IOptions*) are
//   provided by the runtime and need no registration; Mediator types (`ISender`, `IPublisher`, `IMediator`)
//   are resolved through `MediatorExpression` instead.
// - `GetFieldName` names fields `__fw_<Name>`; generic types include the fully qualified type argument with
//   non-identifier characters replaced by `_`, so `ILogger<A.Foo>` and `ILogger<B.Foo>` do not share a field.
// - `GetInitExpression` for ILogger<T> uses a NullLogger factory because no logging is configured at that
//   point; `IOptions<T>` is not initialized here and must be handled in service resolution.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class FrameworkServices
{
  public const string MediatorExpression = "__GetMediator()";

  public static bool IsMediatorServiceType(string? typeName)
  {
    if (typeName is null)
      return false;

    string normalized = typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;

    return normalized is "TimeWarp.Mediator.ISender"
        or "TimeWarp.Mediator.IPublisher"
        or "TimeWarp.Mediator.IMediator";
  }

  public static bool IsFrameworkServiceType(string typeName)
  {
    string normalized = typeName;

    if (normalized.StartsWith("global::", StringComparison.Ordinal))
      normalized = normalized[8..];

    return normalized.StartsWith("Microsoft.Extensions.Configuration.IConfiguration", StringComparison.Ordinal)
        || normalized.StartsWith("Microsoft.Extensions.Logging.ILogger", StringComparison.Ordinal)
        || normalized.StartsWith("TimeWarp.Terminal.ITerminal", StringComparison.Ordinal)
        || normalized.StartsWith("TimeWarp.Nuru.NuruApp", StringComparison.Ordinal)
        || normalized == "System.Threading.CancellationToken"
        || normalized.StartsWith("Microsoft.Extensions.Options.IOptions", StringComparison.Ordinal)
        || normalized.StartsWith("Microsoft.Extensions.Options.IOptionsSnapshot", StringComparison.Ordinal)
        || normalized.StartsWith("Microsoft.Extensions.Options.IOptionsMonitor", StringComparison.Ordinal);
  }

  public static string GetFieldName(string typeName)
  {
    string normalized = typeName;

    if (normalized.StartsWith("global::", StringComparison.Ordinal))
      normalized = normalized[8..];

    int genericIndex = normalized.IndexOf('<', StringComparison.Ordinal);
    if (genericIndex >= 0)
    {
      string genericTypeName = normalized[..genericIndex];
      string typeArg = normalized[(genericIndex + 1)..^1];

      if (typeArg.StartsWith("global::", StringComparison.Ordinal))
        typeArg = typeArg[8..];

      int lastDot = genericTypeName.LastIndexOf('.', StringComparison.Ordinal);
      string simpleGenericName = lastDot >= 0 ? genericTypeName[(lastDot + 1)..] : genericTypeName;

      string qualifiedTypeArg = ToIdentifier(typeArg.Replace("global::", "", StringComparison.Ordinal));

      return $"__fw_{simpleGenericName}_{qualifiedTypeArg}";
    }

    int simpleLastDot = normalized.LastIndexOf('.', StringComparison.Ordinal);
    string simpleName = simpleLastDot >= 0 ? normalized[(simpleLastDot + 1)..] : normalized;

    return $"__fw_{simpleName}";
  }

  private static string ToIdentifier(string typeName)
  {
    char[] chars = typeName.ToCharArray();
    for (int i = 0; i < chars.Length; i++)
    {
      if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_')
        chars[i] = '_';
    }

    return new string(chars);
  }

  public static string GetInitExpression(string typeName)
  {
    string normalized = typeName;

    if (normalized.StartsWith("global::", StringComparison.Ordinal))
      normalized = normalized[8..];

    if (normalized.StartsWith("TimeWarp.Terminal.ITerminal", StringComparison.Ordinal))
      return "new global::TimeWarp.Nuru.NuruCallTerminal(app)";

    if (normalized.StartsWith("Microsoft.Extensions.Configuration.IConfiguration", StringComparison.Ordinal))
      return "configuration";

    if (normalized.StartsWith("TimeWarp.Nuru.NuruApp", StringComparison.Ordinal))
      return "app";

    if (normalized.StartsWith("Microsoft.Extensions.Logging.ILogger", StringComparison.Ordinal))
    {
      int start = normalized.IndexOf('<', StringComparison.Ordinal);
      int end = normalized.LastIndexOf('>', StringComparison.Ordinal);
      string typeArg = start >= 0 && end > start ? normalized[(start + 1)..end] : "object";
      return $"global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance.CreateLogger<{typeArg}>()";
    }

    if (normalized == "System.Threading.CancellationToken")
      return "cancellationToken";

    if (normalized.StartsWith("Microsoft.Extensions.Options.IOptions", StringComparison.Ordinal))
      return "default! /* IOptions<T> should be handled in service resolution */";

    return $"default! /* Unknown framework service: {typeName} */";
  }
}
