#region Purpose
// MCP tool that generates a handler function from a route pattern.
#endregion

namespace TimeWarp.Nuru.Mcp.Tools;

internal sealed class GenerateHandlerTool
{
  [McpServerTool]
  [Description("Generate a handler function from a route pattern")]
  public static string GenerateHandler(
      [Description("Route pattern (e.g., 'deploy {env} --force')")] string pattern)
  {
    try
    {
      CompiledRoute compiledRoute = PatternParser.Parse(pattern);
      return GenerateWithHandlerPattern(pattern, compiledRoute);
    }
    catch (PatternException patternException)
    {
      return $"// Error parsing pattern: {patternException.Message}\n" +
             $"// Pattern: {pattern}\n" +
             "// Please check your route pattern syntax";
    }
  }

  private static string GenerateWithHandlerPattern(string pattern, CompiledRoute compiledRoute)
  {
    StringBuilder stringBuilder = new();
    List<ParameterInfo> parameters = ExtractParameters(compiledRoute);

    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"// Route: {pattern}");
    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"// Specificity Score: {compiledRoute.Specificity}");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// V2 Fluent DSL Pattern with .WithHandler()");
    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// Features:");
    stringBuilder.AppendLine("//   - Source-generated at compile time (AOT compatible)");
    stringBuilder.AppendLine("//   - Type-safe parameter binding");
    stringBuilder.AppendLine("//   - Pipeline behaviors via .AddBehavior()");
    stringBuilder.AppendLine("//   - Endpoint classification via .AsCommand(), .AsQuery(), etc.");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("using TimeWarp.Nuru;");
    stringBuilder.AppendLine("using static System.Console;");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("NuruApp app = NuruApp.CreateBuilder()");

    stringBuilder.Append(CultureInfo.InvariantCulture, $"  .Map(\"{pattern}\")");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    .WithDescription(\"TODO: Add description\")");

    stringBuilder.Append("    .WithHandler(");

    if (parameters.Count == 0)
    {
      stringBuilder.Append("() =>");
    }
    else
    {
      stringBuilder.Append('(');
      stringBuilder.AppendJoin(", ", parameters.Select(eachParameterInfo => $"{eachParameterInfo.Type} {eachParameterInfo.Name}"));
      stringBuilder.Append(") =>");
    }

    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      // TODO: Implement handler logic");

    if (parameters.Count > 0)
    {
      foreach (ParameterInfo parameterInfo in parameters)
      {
        stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"      WriteLine($\"{parameterInfo.DisplayName}: {{{parameterInfo.Name}}}\");");
      }
    }
    else
    {
      stringBuilder.AppendLine("      WriteLine(\"Command executed\");");
    }

    stringBuilder.AppendLine("    })");
    stringBuilder.AppendLine("    .AsCommand()  // or .AsQuery(), .AsIdempotentCommand()");
    stringBuilder.AppendLine("    .Done()");
    stringBuilder.AppendLine("  .Build();");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("return await app.RunAsync(args);");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// Alternative: [NuruRoute] Endpoint Pattern");
    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// For larger apps, use endpoints for auto-discovery:");
    stringBuilder.AppendLine("//");

    string commandName = GenerateCommandName(pattern);
    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"// [NuruRoute(\"{pattern}\", Description = \"TODO: Add description\")]");
    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"// public sealed class {commandName}Endpoint");
    stringBuilder.AppendLine("// {");

    foreach (ParameterInfo parameterInfo in parameters)
    {
      string nullableMarker = parameterInfo.IsOptional ? "?" : "";
      string requiredMarker = parameterInfo.IsOptional ? "" : "required ";
      stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"//   public {requiredMarker}{parameterInfo.Type}{nullableMarker} {parameterInfo.PropertyName} {{ get; init; }}");
    }

    stringBuilder.AppendLine("//");
    stringBuilder.AppendLine("//   internal sealed class Handler(ITerminal terminal)");
    stringBuilder.AppendLine("//   {");
    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"//     public ValueTask<Unit> Handle({commandName}Endpoint request, CancellationToken ct)");
    stringBuilder.AppendLine("//     {");
    stringBuilder.AppendLine("//       // Handler logic here");
    stringBuilder.AppendLine("//       return Unit.ValueTask;");
    stringBuilder.AppendLine("//     }");
    stringBuilder.AppendLine("//   }");
    stringBuilder.AppendLine("// }");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// Adding Pipeline Behaviors");
    stringBuilder.AppendLine("// ═══════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("// Add cross-cutting concerns with .AddBehavior():");
    stringBuilder.AppendLine("//");
    stringBuilder.AppendLine("// NuruApp app = NuruApp.CreateBuilder()");
    stringBuilder.AppendLine("//   .AddBehavior(typeof(LoggingBehavior))      // Global: applies to all routes");
    stringBuilder.AppendLine("//   .AddBehavior(typeof(PerformanceBehavior))  // Global: applies to all routes");
    stringBuilder.AppendLine("//   .AddBehavior(typeof(AuthBehavior))         // Filtered: INuruBehavior<IRequireAuth>");
    stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"//   .Map(\"{pattern}\")");
    stringBuilder.AppendLine("//     .WithHandler(...)");
    stringBuilder.AppendLine("//     .Implements<IRequireAuth>()  // Opt-in to filtered behaviors");
    stringBuilder.AppendLine("//     .AsCommand()");
    stringBuilder.AppendLine("//     .Done()");
    stringBuilder.AppendLine("//   .Build();");

    return stringBuilder.ToString();
  }

  private static List<ParameterInfo> ExtractParameters(CompiledRoute compiledRoute)
  {
    List<ParameterInfo> parameters = [];

    foreach (RouteMatcher routeMatcher in compiledRoute.PositionalMatchers)
    {
      if (routeMatcher is ParameterMatcher parameterMatcher)
      {
        parameters.Add(new ParameterInfo
        {
          Name = ToCamelCase(parameterMatcher.Name),
          PropertyName = ToPascalCase(parameterMatcher.Name),
          DisplayName = parameterMatcher.Name,
          Type = GetParameterType(parameterMatcher),
          Description = parameterMatcher.Description,
          IsOptional = parameterMatcher.IsOptional,
          IsCatchAll = parameterMatcher.IsCatchAll
        });
      }
    }

    foreach (OptionMatcher optionMatcher in compiledRoute.OptionMatchers)
    {
      string optionName = optionMatcher.MatchPattern.TrimStart('-');
      string paramName = ToCamelCase(optionMatcher.ParameterName ?? optionName);

      if (optionMatcher.ExpectsValue)
      {
        parameters.Add(new ParameterInfo
        {
          Name = paramName,
          PropertyName = ToPascalCase(optionMatcher.ParameterName ?? optionName),
          DisplayName = optionMatcher.MatchPattern,
          Type = "string",
          Description = optionMatcher.Description,
          IsOptional = true,
          IsOption = true
        });
      }
      else
      {
        parameters.Add(new ParameterInfo
        {
          Name = paramName,
          PropertyName = ToPascalCase(optionName),
          DisplayName = optionMatcher.MatchPattern,
          Type = "bool",
          Description = optionMatcher.Description,
          IsOption = true,
          IsFlag = true
        });
      }
    }

    return parameters;
  }

  private static string GetParameterType(ParameterMatcher parameterMatcher)
  {
    if (parameterMatcher.IsCatchAll)
    {
      return "string[]";
    }

    string baseType = parameterMatcher.Constraint?.ToLowerInvariant() switch
    {
      "int" => "int",
      "double" => "double",
      "bool" => "bool",
      "datetime" => "DateTime",
      "guid" => "Guid",
      "long" => "long",
      "float" => "float",
      "decimal" => "decimal",
      _ => "string"
    };

    if (parameterMatcher.IsOptional && baseType != "string")
    {
      return $"{baseType}?";
    }

    if (parameterMatcher.IsOptional && baseType == "string")
    {
      return "string?";
    }

    return baseType;
  }

  private static string GenerateCommandName(string pattern)
  {
    string[] parts = pattern.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    StringBuilder nameStringBuilder = new();

    for (int i = 0; i < Math.Min(2, parts.Length); i++)
    {
      string part = parts[i];
      if (part.StartsWith('{', StringComparison.Ordinal) || part.StartsWith('-', StringComparison.Ordinal))
        break;

      nameStringBuilder.Append(ToPascalCase(part));
    }

    if (nameStringBuilder.Length == 0)
    {
      nameStringBuilder.Append("Custom");
    }

    return nameStringBuilder.ToString();
  }

  private static string ToCamelCase(string input)
  {
    if (string.IsNullOrEmpty(input))
      return input;

    string cleaned = input.Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
    if (cleaned.Length == 0)
      return input;

    return char.ToLowerInvariant(cleaned[0]) + cleaned[1..];
  }

  private static string ToPascalCase(string input)
  {
    if (string.IsNullOrEmpty(input))
      return input;

    string cleaned = input.Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal);
    if (cleaned.Length == 0)
      return input;

    return char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
  }

  private sealed class ParameterInfo
  {
    public required string Name { get; init; }
    public required string PropertyName { get; init; }
    public required string DisplayName { get; init; }
    public required string Type { get; init; }
    public string? Description { get; init; }
    public bool IsOptional { get; init; }
    public bool IsCatchAll { get; init; }
    public bool IsOption { get; init; }
    public bool IsFlag { get; init; }
  }
}
