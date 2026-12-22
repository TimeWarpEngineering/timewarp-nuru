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
  public static void EmitCommandClasses(StringBuilder stringBuilder, IEnumerable<RouteDefinition> routes, string methodSuffix)
  {
    int routeIndex = 0;
    bool hasAny = false;

    foreach (RouteDefinition routeDefinition in routes)
    {
      if (HasCommandClass(routeDefinition))
      {
        if (!hasAny)
        {
          stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
          stringBuilder.AppendLine("  // GENERATED COMMAND CLASSES");
          stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
          stringBuilder.AppendLine();
          hasAny = true;
        }

        EmitCommandClass(stringBuilder, routeDefinition, routeIndex, methodSuffix);
      }

      routeIndex++;
    }

    if (hasAny)
    {
      stringBuilder.AppendLine();
    }
  }

  public static bool HasCommandClass(RouteDefinition routeDefinition) =>
    routeDefinition.HandlerDefinition.HandlerKind is HandlerKind.Delegate or HandlerKind.Method;

  private static void EmitCommandClass(StringBuilder stringBuilder, RouteDefinition routeDefinition, int routeIndex, string methodSuffix)
  {
    string className = GetCommandClassName(routeIndex, methodSuffix);
    string interfaces = BuildInterfaceList(routeDefinition);

    if (string.IsNullOrEmpty(interfaces))
    {
      stringBuilder.AppendLine($"  private sealed class {className}");
    }
    else
    {
      stringBuilder.AppendLine($"  private sealed class {className} : {interfaces}");
    }

    stringBuilder.AppendLine("  {");

    EmitParameterProperties(stringBuilder, routeDefinition, routeDefinition.HandlerDefinition);

    EmitInterfaceProperties(stringBuilder, routeDefinition);

    stringBuilder.AppendLine("  }");
    stringBuilder.AppendLine();
  }

  internal static string GetCommandClassName(int routeIndex, string methodSuffix)
  {
    return $"__Route{methodSuffix}_{routeIndex}_Command";
  }

  internal static string GetParameterPropertyName(ParameterDefinition parameterDefinition) => ToPascalCase(parameterDefinition.Name);

  internal static string GetOptionPropertyName(OptionDefinition optionDefinition) =>
    ToPascalCase(optionDefinition.LongForm ?? optionDefinition.ParameterName ?? optionDefinition.ShortForm ?? "option");

  private static string BuildInterfaceList(RouteDefinition routeDefinition)
  {
    if (!routeDefinition.HasImplements)
      return string.Empty;

    return string.Join(", ", routeDefinition.ImplementsEquatableArray.Select(interfaceImplementationDefinition => interfaceImplementationDefinition.FullInterfaceTypeName));
  }

  private static void EmitParameterProperties(StringBuilder stringBuilder, RouteDefinition routeDefinition, HandlerDefinition handlerDefinition)
  {
    IEnumerable<ParameterDefinition> parameters = routeDefinition.Parameters;
    bool hasParams = false;

    foreach (ParameterDefinition parameterDefinition in parameters)
    {
      if (!hasParams)
      {
        stringBuilder.AppendLine("    // Route parameters");
        hasParams = true;
      }

      string propertyName = GetParameterPropertyName(parameterDefinition);
      string propertyType = GetPropertyType(parameterDefinition, handlerDefinition);

      stringBuilder.AppendLine($"    public {propertyType} {propertyName} {{ get; init; }}");
    }

    IEnumerable<OptionDefinition> options = routeDefinition.Options;

    foreach (OptionDefinition optionDefinition in options)
    {
      if (!hasParams)
      {
        stringBuilder.AppendLine("    // Route parameters");
        hasParams = true;
      }

      string propertyName = GetOptionPropertyName(optionDefinition);
      string propertyType = GetOptionPropertyType(optionDefinition, handlerDefinition);

      stringBuilder.AppendLine($"    public {propertyType} {propertyName} {{ get; init; }}");
    }
  }

  private static string GetOptionPropertyType(OptionDefinition optionDefinition, HandlerDefinition handlerDefinition)
  {
    if (optionDefinition.IsFlag)
      return "bool";

    string? matchName = optionDefinition.ParameterName ?? optionDefinition.LongForm;
    if (matchName is not null)
    {
      ParameterBinding? handlerParameterBinding = handlerDefinition.ParametersEquatableArray
        .FirstOrDefault(parameterBinding => string.Equals(parameterBinding.SourceName, matchName, StringComparison.OrdinalIgnoreCase)
                          || string.Equals(parameterBinding.ParameterName, matchName, StringComparison.OrdinalIgnoreCase));

      if (handlerParameterBinding is not null)
        return handlerParameterBinding.ParameterTypeName;
    }

    return optionDefinition.ResolvedClrTypeName ?? "string";
  }

  private static void EmitInterfaceProperties(StringBuilder stringBuilder, RouteDefinition routeDefinition)
  {
    if (!routeDefinition.HasImplements)
      return;

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    // Interface implementations (from .Implements<T>())");

    foreach (InterfaceImplementationDefinition interfaceImplementationDefinition in routeDefinition.ImplementsEquatableArray)
    {
      foreach (PropertyAssignment propertyAssignment in interfaceImplementationDefinition.PropertiesEquatableArray)
      {
        stringBuilder.AppendLine($"    public {propertyAssignment.PropertyType} {propertyAssignment.PropertyName} {{ get; set; }} = {propertyAssignment.ValueExpression};");
      }
    }
  }

  private static string GetPropertyType(ParameterDefinition parameterDefinition, HandlerDefinition handlerDefinition)
  {
    ParameterBinding? handlerParameterBinding = handlerDefinition.ParametersEquatableArray
      .FirstOrDefault(parameterBinding => string.Equals(parameterBinding.SourceName, parameterDefinition.Name, StringComparison.OrdinalIgnoreCase));

    if (handlerParameterBinding is not null)
      return handlerParameterBinding.ParameterTypeName;

    if (!string.IsNullOrEmpty(parameterDefinition.ResolvedClrTypeName))
      return parameterDefinition.ResolvedClrTypeName;

    if (parameterDefinition.IsCatchAll)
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

    StringBuilder resultStringBuilder = new();

    foreach (string part in parts)
    {
      if (part.Length > 0)
      {
        resultStringBuilder.Append(char.ToUpperInvariant(part[0]));
        if (part.Length > 1)
          resultStringBuilder.Append(part[1..]);
      }
    }

    return resultStringBuilder.ToString();
  }
}
