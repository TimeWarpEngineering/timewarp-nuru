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
  public static void Emit(StringBuilder sb, AppModel model)
  {
    sb.AppendLine("  private static void PrintVersion(ITerminal terminal)");
    sb.AppendLine("  {");

    if (model.Name is not null)
    {
      sb.AppendLine(
        $"    terminal.Write(\"{EmitterStringUtils.EscapeForStringLiteral(model.Name)} \");");
    }

    sb.AppendLine("    string? version = typeof(GeneratedInterceptor).Assembly");
    sb.AppendLine("      .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()");
    sb.AppendLine("      ?.InformationalVersion");
    sb.AppendLine("      ?? typeof(GeneratedInterceptor).Assembly.GetName().Version?.ToString()");
    sb.AppendLine("      ?? \"1.0.0\";");
    sb.AppendLine("    terminal.WriteLine(version);");

    sb.AppendLine("  }");
  }

}
