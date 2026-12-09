#region Purpose
// Emits generated command classes for delegate routes.
// These classes hold route parameters and implement interfaces from .Implements<T>().
#endregion

#region Design
// - Only fluent routes with a lambda or method-group handler get a generated class; endpoint routes use their
//   own class. Method-group handlers must be included, otherwise a behavior on such a route references a
//   `__command` that is never created.
// - The class name carries the app's method suffix because route indices are per app: two apps in one
//   compilation each have a route 0.
// - Property names for parameters and options are shared with the behavior emitter's command initializer. An
//   option property is LongForm, else ParameterName for value options, else ShortForm for short-only options.
// - Property types prefer the matching handler parameter type (parameters by name, options by parameter name
//   or long form, case-insensitive) over the constraint name, because a custom converter constraint ("email")
//   differs from the real type (EmailAddress). Fallbacks: resolved CLR type, string[] for catch-all, then
//   string; flags are bool.
// - Interface properties from .Implements<T>() are auto-properties with a set accessor and initializer to
//   satisfy `{ get; set; }` contracts; the value is baked in at compile time so the setter is effectively
//   unused.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class CommandClassEmitter
{
  public static void EmitCommandClasses(StringBuilder sb, IEnumerable<RouteDefinition> routes, string methodSuffix)
  {
    int routeIndex = 0;
    bool hasAny = false;

    foreach (RouteDefinition route in routes)
    {
      if (HasCommandClass(route))
      {
        if (!hasAny)
        {
          sb.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
          sb.AppendLine("  // GENERATED COMMAND CLASSES");
          sb.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
          sb.AppendLine();
          hasAny = true;
        }

        EmitCommandClass(sb, route, routeIndex, methodSuffix);
      }

      routeIndex++;
    }

    if (hasAny)
    {
      sb.AppendLine();
    }
  }

  public static bool HasCommandClass(RouteDefinition route) =>
    route.Handler.HandlerKind is HandlerKind.Delegate or HandlerKind.Method;

  private static void EmitCommandClass(StringBuilder sb, RouteDefinition route, int routeIndex, string methodSuffix)
  {
    string className = GetCommandClassName(routeIndex, methodSuffix);
    string interfaces = BuildInterfaceList(route);

    if (string.IsNullOrEmpty(interfaces))
    {
      sb.AppendLine($"  private sealed class {className}");
    }
    else
    {
      sb.AppendLine($"  private sealed class {className} : {interfaces}");
    }

    sb.AppendLine("  {");

    EmitParameterProperties(sb, route, route.Handler);

    EmitInterfaceProperties(sb, route);

    sb.AppendLine("  }");
    sb.AppendLine();
  }

  internal static string GetCommandClassName(int routeIndex, string methodSuffix)
  {
    return $"__Route{methodSuffix}_{routeIndex}_Command";
  }

  internal static string GetParameterPropertyName(ParameterDefinition param) => ToPascalCase(param.Name);

  internal static string GetOptionPropertyName(OptionDefinition option) =>
    ToPascalCase(option.LongForm ?? option.ParameterName ?? option.ShortForm ?? "option");

  private static string BuildInterfaceList(RouteDefinition route)
  {
    if (!route.HasImplements)
      return string.Empty;

    return string.Join(", ", route.Implements.Select(i => i.FullInterfaceTypeName));
  }

  private static void EmitParameterProperties(StringBuilder sb, RouteDefinition route, HandlerDefinition handler)
  {
    IEnumerable<ParameterDefinition> parameters = route.Parameters;
    bool hasParams = false;

    foreach (ParameterDefinition param in parameters)
    {
      if (!hasParams)
      {
        sb.AppendLine("    // Route parameters");
        hasParams = true;
      }

      string propertyName = GetParameterPropertyName(param);
      string propertyType = GetPropertyType(param, handler);

      sb.AppendLine($"    public {propertyType} {propertyName} {{ get; init; }}");
    }

    IEnumerable<OptionDefinition> options = route.Options;

    foreach (OptionDefinition option in options)
    {
      if (!hasParams)
      {
        sb.AppendLine("    // Route parameters");
        hasParams = true;
      }

      string propertyName = GetOptionPropertyName(option);
      string propertyType = GetOptionPropertyType(option, handler);

      sb.AppendLine($"    public {propertyType} {propertyName} {{ get; init; }}");
    }
  }

  private static string GetOptionPropertyType(OptionDefinition option, HandlerDefinition handler)
  {
    if (option.IsFlag)
      return "bool";

    string? matchName = option.ParameterName ?? option.LongForm;
    if (matchName is not null)
    {
      ParameterBinding? handlerParam = handler.Parameters
        .FirstOrDefault(p => string.Equals(p.SourceName, matchName, StringComparison.OrdinalIgnoreCase)
                          || string.Equals(p.ParameterName, matchName, StringComparison.OrdinalIgnoreCase));

      if (handlerParam is not null)
        return handlerParam.ParameterTypeName;
    }

    return option.ResolvedClrTypeName ?? "string";
  }

  private static void EmitInterfaceProperties(StringBuilder sb, RouteDefinition route)
  {
    if (!route.HasImplements)
      return;

    sb.AppendLine();
    sb.AppendLine("    // Interface implementations (from .Implements<T>())");

    foreach (InterfaceImplementationDefinition impl in route.Implements)
    {
      foreach (PropertyAssignment prop in impl.Properties)
      {
        sb.AppendLine($"    public {prop.PropertyType} {prop.PropertyName} {{ get; set; }} = {prop.ValueExpression};");
      }
    }
  }

  private static string GetPropertyType(ParameterDefinition param, HandlerDefinition handler)
  {
    ParameterBinding? handlerParam = handler.Parameters
      .FirstOrDefault(p => string.Equals(p.SourceName, param.Name, StringComparison.OrdinalIgnoreCase));

    if (handlerParam is not null)
      return handlerParam.ParameterTypeName;

    if (!string.IsNullOrEmpty(param.ResolvedClrTypeName))
      return param.ResolvedClrTypeName;

    if (param.IsCatchAll)
      return "string[]";

    return "string";
  }

  private static string ToPascalCase(string value)
  {
    if (string.IsNullOrEmpty(value))
      return value;

    string[] parts = value.Split(['-', '_'], StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 1)
    {
      return char.ToUpperInvariant(value[0]) + value[1..];
    }

    StringBuilder result = new();

    foreach (string part in parts)
    {
      if (part.Length > 0)
      {
        result.Append(char.ToUpperInvariant(part[0]));
        if (part.Length > 1)
          result.Append(part[1..]);
      }
    }

    return result.ToString();
  }
}
