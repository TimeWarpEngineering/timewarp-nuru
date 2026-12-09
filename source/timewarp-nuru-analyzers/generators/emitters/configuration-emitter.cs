#region Purpose
// Emits configuration loading code for AddConfiguration() DSL method.
// Generates code that builds IConfigurationRoot at runtime startup.
#endregion

#region Design
// - Configuration is built in RunAsync_Intercepted after the route filter and reads `__configArgList` emitted
//   by JsonArgsEmitter.EmitPrepare.
// - AddCommandLine receives only the overrides the route filter dropped: nothing after `--`, and no route
//   token such as a declared `--name:value`, which AddCommandLine would read as a key taking the next
//   argument.
// - User secrets are added in DEBUG builds only.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ConfigurationEmitter
{
  public static void Emit(StringBuilder stringBuilder, int indent = 4)
  {
    string ind = new(' ', indent);

    stringBuilder.AppendLine($"{ind}// ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine($"{ind}// CONFIGURATION (from AddConfiguration())");
    stringBuilder.AppendLine($"{ind}// ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();

    EmitEnvironmentDetection(stringBuilder, ind);
    stringBuilder.AppendLine();

    EmitApplicationNameExtraction(stringBuilder, ind);
    stringBuilder.AppendLine();

    EmitConfigurationBuilder(stringBuilder, ind);
    stringBuilder.AppendLine();
  }

  private static void EmitEnvironmentDetection(StringBuilder stringBuilder, string ind)
  {
    stringBuilder.AppendLine($"{ind}// Determine environment");
    stringBuilder.AppendLine($"{ind}string __configBasePath = global::System.AppContext.BaseDirectory;");
    stringBuilder.AppendLine($"{ind}string __configEnv = global::System.Environment.GetEnvironmentVariable(\"DOTNET_ENVIRONMENT\")");
    stringBuilder.AppendLine($"{ind}  ?? global::System.Environment.GetEnvironmentVariable(\"ASPNETCORE_ENVIRONMENT\")");
    stringBuilder.AppendLine($"{ind}  ?? \"Production\";");
  }

  private static void EmitApplicationNameExtraction(StringBuilder stringBuilder, string ind)
  {
    stringBuilder.AppendLine($"{ind}// Get sanitized application name for app-specific config files");
    stringBuilder.AppendLine($"{ind}string? __configAppName = global::System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name;");
    stringBuilder.AppendLine($"{ind}if (!string.IsNullOrEmpty(__configAppName))");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __configAppName = __configAppName");
    stringBuilder.AppendLine($"{ind}    .Replace(global::System.IO.Path.DirectorySeparatorChar, '_')");
    stringBuilder.AppendLine($"{ind}    .Replace(global::System.IO.Path.AltDirectorySeparatorChar, '_');");
    stringBuilder.AppendLine($"{ind}}}");
  }

  private static void EmitConfigurationBuilder(StringBuilder stringBuilder, string ind)
  {
    stringBuilder.AppendLine($"{ind}// Build configuration from multiple sources");
    stringBuilder.AppendLine($"{ind}global::Microsoft.Extensions.Configuration.IConfigurationBuilder __configBuilder =");
    stringBuilder.AppendLine($"{ind}  new global::Microsoft.Extensions.Configuration.ConfigurationBuilder()");
    stringBuilder.AppendLine($"{ind}    .SetBasePath(__configBasePath)");
    stringBuilder.AppendLine($"{ind}    .AddJsonFile(\"appsettings.json\", optional: true, reloadOnChange: false)");
    stringBuilder.AppendLine($"{ind}    .AddJsonFile($\"appsettings.{{__configEnv}}.json\", optional: true, reloadOnChange: false);");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"{ind}// Add application-specific settings files (.NET 10 convention)");
    stringBuilder.AppendLine($"{ind}if (!string.IsNullOrEmpty(__configAppName))");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __configBuilder");
    stringBuilder.AppendLine($"{ind}    .AddJsonFile($\"{{__configAppName}}.settings.json\", optional: true, reloadOnChange: false)");
    stringBuilder.AppendLine($"{ind}    .AddJsonFile($\"{{__configAppName}}.settings.{{__configEnv}}.json\", optional: true, reloadOnChange: false);");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"{ind}// User secrets (Development/DEBUG only)");
    stringBuilder.AppendLine("#if DEBUG");
    stringBuilder.AppendLine($"{ind}if (__configEnv == \"Development\")");
    stringBuilder.AppendLine($"{ind}{{");
    stringBuilder.AppendLine($"{ind}  __configBuilder.AddUserSecrets(global::System.Reflection.Assembly.GetEntryAssembly()!, optional: true, reloadOnChange: false);");
    stringBuilder.AppendLine($"{ind}}}");
    stringBuilder.AppendLine("#endif");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"{ind}// Environment variables and command line arguments");
    stringBuilder.AppendLine($"{ind}__configBuilder.AddEnvironmentVariables();");
    stringBuilder.AppendLine($"{ind}__configBuilder.AddCommandLine([.. __configArgList]);");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"{ind}// Build the configuration");
    stringBuilder.AppendLine($"{ind}global::Microsoft.Extensions.Configuration.IConfigurationRoot configuration = __configBuilder.Build();");
  }
}
