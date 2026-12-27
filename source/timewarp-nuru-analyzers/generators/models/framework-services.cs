#region Purpose
// Registry of framework service types the NuruApp runtime always provides, so they need no registration.
#endregion

#region Design
// - Framework services (IConfiguration, ILogger, ITerminal, NuruApp, CancellationToken, IOptions<T>) are
//   provided by the runtime and need no registration; Mediator types (`ISender`, `IPublisher`, `IMediator`)
//   are resolved through `MediatorExpression` instead.
// - Generic framework fields encode the qualified argument with TypeNameSuffix so punctuation
//   and underscores remain distinct.
// - Options resolve lazily from the app configuration.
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
    string normalized = CSharpIdentifierUtils.WithoutGlobalPrefix(typeName);
    return normalized is "Microsoft.Extensions.Configuration.IConfiguration"
        or "Microsoft.Extensions.Configuration.IConfigurationRoot"
        or "TimeWarp.Terminal.ITerminal"
        or "TimeWarp.Nuru.NuruApp"
        or "System.Threading.CancellationToken"
        || LoggerExpressions.IsLoggingServiceType(normalized)
        || ServiceResolverEmitter.TryGetOptionsInnerType(normalized, out _);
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

      int lastDot = genericTypeName.LastIndexOf('.', StringComparison.Ordinal);
      string simpleGenericName = lastDot >= 0 ? genericTypeName[(lastDot + 1)..] : genericTypeName;

      string qualifiedTypeArg = CSharpIdentifierUtils.TypeNameSuffix(typeArg);

      return $"__fw_{simpleGenericName}_{qualifiedTypeArg}";
    }

    int simpleLastDot = normalized.LastIndexOf('.', StringComparison.Ordinal);
    string simpleName = simpleLastDot >= 0 ? normalized[(simpleLastDot + 1)..] : normalized;

    return $"__fw_{simpleName}";
  }

  public static string GetFieldRead(string typeName)
  {
    if (ServiceResolverEmitter.TryGetOptionsInnerType(typeName, out _))
      return ServiceScopeExpressions.ResolverName(GetFieldName(typeName)) + "()";

    return CSharpIdentifierUtils.WithoutGlobalPrefix(typeName) == "System.Threading.CancellationToken"
      ? "__fw_CancellationToken.GetValueOrDefault()"
      : GetFieldName(typeName) + "!";
  }

  public static string GetInitExpression(string typeName)
  {
    return CSharpIdentifierUtils.WithoutGlobalPrefix(typeName) switch
    {
      "TimeWarp.Terminal.ITerminal" => "new global::TimeWarp.Nuru.NuruCallTerminal(app)",
      "Microsoft.Extensions.Configuration.IConfiguration" or "Microsoft.Extensions.Configuration.IConfigurationRoot" => "configuration",
      "TimeWarp.Nuru.NuruApp" => "app",
      "System.Threading.CancellationToken" => "global::System.Threading.CancellationToken.None",
      _ => throw new InvalidOperationException($"Unknown framework service: {typeName}")
    };
  }
}
