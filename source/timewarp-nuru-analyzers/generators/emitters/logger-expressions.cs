#region Purpose
// The one place generated code gets a logger from. Delegate handler parameters, endpoint handler
// constructors, and behavior constructors all resolve ILogger<T>, ILogger, and ILoggerFactory here,
// so every injection site receives the same logger, delegates included.
#endregion

#region Design
// The logger factory source is chosen per app (see InterceptorEmitter.GetLoggerFactorySource)
// and has two shapes: a static __loggerFactory field built from AddLogging (the lambda body, or no
// providers for a parameterless AddLogging(); non-null), or app.LoggerFactory for telemetry
// logging (nullable, so the expression falls back to a NullLogger). With neither, the logger is a
// NullLogger and NURU_H007 warns. Code shared by every app in the compilation reads CurrentAppFactory
// instead, a nullable field EnsureServicesInitialized sets to the running app's source. Types are
// matched by full name, so a user interface whose name merely contains "ILogger" is resolved as an
// ordinary service, not as a logger.
// - `IsLoggerFactoryType` matches only the non-generic `ILoggerFactory`; `ILogger<ILoggerFactory>` is a
//   logger, not the factory.
// - The logging-service expression builder must only be called when `IsLoggingServiceType` is true.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class LoggerExpressions
{
  private const string LoggingNamespace = "Microsoft.Extensions.Logging.";
  private const string NullLoggerFactory = "global::Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance";

  public const string CurrentAppFactory = "__nuruLoggerFactory";

  public static bool IsLoggingServiceType(string? typeName)
  {
    if (typeName is null)
      return false;

    string normalized = typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;
    if (!normalized.StartsWith(LoggingNamespace, StringComparison.Ordinal))
      return false;

    string name = normalized[LoggingNamespace.Length..];
    return name is "ILogger" or "ILoggerFactory"
      || (name.StartsWith("ILogger<", StringComparison.Ordinal) && name.EndsWith('>', StringComparison.Ordinal));
  }

  public static bool IsLoggerFactoryType(string? typeName)
  {
    if (typeName is null)
      return false;

    string normalized = typeName.StartsWith("global::", StringComparison.Ordinal) ? typeName[8..] : typeName;
    return normalized == LoggingNamespace + "ILoggerFactory";
  }

  public static string GetCategoryTypeName(string loggerTypeName)
  {
    int start = loggerTypeName.IndexOf('<', StringComparison.Ordinal);
    int end = loggerTypeName.LastIndexOf('>', StringComparison.Ordinal);

    return start >= 0 && end > start ? loggerTypeName[(start + 1)..end] : "object";
  }

  public static string Resolve(string typeName, string? loggerFactoryFieldName)
  {
    bool runtimeFactory = loggerFactoryFieldName is CurrentAppFactory
      || loggerFactoryFieldName?.Contains('.', StringComparison.Ordinal) == true;

    if (IsLoggerFactoryType(typeName))
    {
      return loggerFactoryFieldName switch
      {
        null => NullLoggerFactory,
        _ when runtimeFactory => $"({loggerFactoryFieldName} ?? {NullLoggerFactory})",
        _ => loggerFactoryFieldName
      };
    }

    string category = GetCategoryTypeName(typeName);
    if (loggerFactoryFieldName is null)
      return $"{NullLoggerFactory}.CreateLogger<{category}>()";

    if (runtimeFactory)
      return $"({loggerFactoryFieldName}?.CreateLogger<{category}>() ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<{category}>.Instance)";

    return $"{loggerFactoryFieldName}.CreateLogger<{category}>()";
  }
}
