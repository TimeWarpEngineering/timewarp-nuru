#region Purpose
// Emits version output generation code.
// Generates the PrintVersion method for --version flag handling.
#endregion

#region Design
// - The version is read from the assembly at runtime; the emitted code does not embed it.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class VersionEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel)
  {
    stringBuilder.AppendLine("  private static void PrintVersion(ITerminal terminal)");
    stringBuilder.AppendLine("  {");

    if (appModel.Name is not null)
    {
      stringBuilder.AppendLine(
        $"    terminal.Write(\"{EmitterStringUtils.EscapeForStringLiteral(appModel.Name)} \");");
    }

    stringBuilder.AppendLine("    string? version = typeof(GeneratedInterceptor).Assembly");
    stringBuilder.AppendLine("      .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()");
    stringBuilder.AppendLine("      ?.InformationalVersion");
    stringBuilder.AppendLine("      ?? typeof(GeneratedInterceptor).Assembly.GetName().Version?.ToString()");
    stringBuilder.AppendLine("      ?? \"1.0.0\";");
    stringBuilder.AppendLine("    terminal.WriteLine(version);");

    stringBuilder.AppendLine("  }");
  }

}
