#region Purpose
// Emits REPL (Read-Eval-Print Loop) support code.
// Generates the RunReplAsync method.
#endregion

#region Design
// - RunReplAsync calls ExecuteRouteAsync directly, the same route matching core RunAsync uses.
// - It forwards the session's per-command linked token so Ctrl+C cancels the running command.
// - Direct REPL entry also initializes the shared completion provider and source registry.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class ReplEmitter
{
  public static void Emit(StringBuilder stringBuilder, AppModel appModel, string methodSuffix)
  {
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine("  // REPL (INTERACTIVE MODE) SUPPORT");
    stringBuilder.AppendLine("  // ═══════════════════════════════════════════════════════════════════════════════");
    stringBuilder.AppendLine();

    stringBuilder.AppendLine($"  private static async global::System.Threading.Tasks.Task<int> RunReplAsync{methodSuffix}(global::TimeWarp.Nuru.NuruApp app, global::System.Threading.CancellationToken cancellationToken = default)");
    stringBuilder.AppendLine("  {");
    stringBuilder.AppendLine($"    app.ShellCompletionProvider ??= __shellCompletionProvider{methodSuffix};");
    stringBuilder.AppendLine("    app.ConfigureCompletionRegistry();");
    stringBuilder.AppendLine("    global::TimeWarp.Nuru.ReplOptions replOptions = app.ReplOptions ?? new global::TimeWarp.Nuru.ReplOptions();");
    stringBuilder.AppendLine();
    stringBuilder.AppendLine("    try");
    stringBuilder.AppendLine("    {");
    stringBuilder.AppendLine("      return await global::TimeWarp.Nuru.ReplSession.RunAsync(");
    stringBuilder.AppendLine("        app,");
    stringBuilder.AppendLine("        replOptions,");
    stringBuilder.AppendLine("        app.ShellCompletionProvider,");
    stringBuilder.AppendLine($"        static (nuruApp, args, ct) => ExecuteRouteAsync{methodSuffix}(nuruApp, args, ct, fromRepl: true),");
    stringBuilder.AppendLine("        app.LoggerFactory,");
    stringBuilder.AppendLine("        cancellationToken");
    stringBuilder.AppendLine("      ).ConfigureAwait(false);");
    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("    finally");
    stringBuilder.AppendLine("    {");
    if (appModel.UseMicrosoftDependencyInjection)
    {
      stringBuilder.AppendLine($"      await global::TimeWarp.Nuru.NuruCommandLease.ResetSessionAsync(__serviceProvider{methodSuffix}).ConfigureAwait(false);");
    }
    else
    {
      stringBuilder.AppendLine("      await EndReplSessionServicesAsync().ConfigureAwait(false);");
    }

    stringBuilder.AppendLine("    }");
    stringBuilder.AppendLine("  }");
  }

}
