#region Purpose
// Implements the built-in REPL commands that operate on the session, terminal, and history.
#endregion

#region Design
// - ShowKeyBindings: accepts --profile/-p, --key/-k, --function/-f and --detailed/-d; a bare
//   argument that names a known profile also selects it. Without a profile, the session's active
//   profile is shown. A flag missing its value prints usage instead of throwing.
#endregion

namespace TimeWarp.Nuru;

internal sealed class ReplCommands
{
  private readonly ReplSession Session;
  private readonly ITerminal Terminal;
  private readonly ReplHistory History;

  internal ReplCommands
  (
    ReplSession session,
    ITerminal terminal,
    ReplHistory history
  )
  {
    Session = session ?? throw new ArgumentNullException(nameof(session));
    Terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
    History = history ?? throw new ArgumentNullException(nameof(history));
  }

  public void ShowHistory()
  {
    if (History.Count == 0)
    {
      Terminal.WriteLine("No commands in history.");
      return;
    }

    Terminal.WriteLine("Command History:");
    IReadOnlyList<string> items = History.AsReadOnly;
    for (int i = 0; i < items.Count; i++)
    {
      Terminal.WriteLine($"  {i + 1}: {items[i]}");
    }
  }

  public async Task ShowHistoryAsync()
  {
    if (History.Count == 0)
    {
      await Terminal.WriteLineAsync("No commands in history.").ConfigureAwait(false);
      return;
    }

    await Terminal.WriteLineAsync("Command History:").ConfigureAwait(false);
    IReadOnlyList<string> items = History.AsReadOnly;
    for (int i = 0; i < items.Count; i++)
    {
      await Terminal.WriteLineAsync($"  {i + 1}: {items[i]}").ConfigureAwait(false);
    }
  }

  public void ClearHistory()
  {
    History.Clear();
  }

  public Task ClearHistoryAsync()
  {
    History.Clear();
    return Task.CompletedTask;
  }

  public Task ClearScreenAsync()
  {
    Terminal.Clear();
    return Task.CompletedTask;
  }

  public void ShowKeyBindings(string[] args, string activeProfileName)
  {
    ArgumentNullException.ThrowIfNull(args);

    string? profile = null;
    string? key = null;
    string? function = null;
    bool detailed = false;

    for (int index = 1; index < args.Length; index++)
    {
      string arg = args[index];
      if (arg is "--detailed" or "-d")
      {
        detailed = true;
        continue;
      }

      if (arg is "--profile" or "-p")
      {
        if (!TryTakeValue(args, ref index, out profile))
        {
          WriteKeyBindingsUsage("Missing value for --profile.");
          return;
        }

        continue;
      }

      if (arg is "--key" or "-k")
      {
        if (!TryTakeValue(args, ref index, out key))
        {
          WriteKeyBindingsUsage("Missing value for --key.");
          return;
        }

        continue;
      }

      if (arg is "--function" or "-f")
      {
        if (!TryTakeValue(args, ref index, out function))
        {
          WriteKeyBindingsUsage("Missing value for --function.");
          return;
        }

        continue;
      }

      if (profile is null && KeyBindingCatalog.IsKnownProfile(arg))
      {
        profile = arg;
        continue;
      }

      WriteKeyBindingsUsage($"Unknown argument '{arg}'.");
      return;
    }

    string profileName = profile ?? activeProfileName;
    try
    {
      Terminal.WriteLine(KeyBindingCatalog.Render(profileName, key, function, detailed));
    }
    catch (ArgumentException exception)
    {
      Terminal.WriteErrorLine(exception.Message);
    }
  }

  private void WriteKeyBindingsUsage(string message)
  {
    Terminal.WriteErrorLine(message);
    Terminal.WriteErrorLine
    (
      "Usage: key-bindings [--profile <name>] [--key <chord>] [--function <name>] [--detailed]"
    );
  }

  private static bool TryTakeValue(string[] args, ref int index, out string? value)
  {
    if (index + 1 >= args.Length || args[index + 1].StartsWith('-', StringComparison.Ordinal))
    {
      value = null;
      return false;
    }

    index++;
    value = args[index];
    return true;
  }
}
