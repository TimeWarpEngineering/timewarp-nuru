#!/usr/bin/env -S dotnet --
#:package TimeWarp.Amuru

#region Purpose
// Exercise the REPL's Linux shortcuts in a controlling terminal on the standalone runner.
#endregion

#region Design
// util-linux script supplies the PTY and -e propagates the child's exit code. Use Amuru's
// underlying CliWrap pipes because prompts and cursor queries arrive without newlines.
// Send Alt chords separately so ReadKey sees exactly one escape sequence.
// The reader disables signal keys before printing each prompt, so it is safe to send Ctrl+Z then.
#endregion

using CliWrap;
using System.Text;
using System.Threading.Channels;

string ciDirectory = AppContext.GetData("EntryPointFileDirectoryPath") as string ?? ".";
string replDirectory = Path.GetFullPath(Path.Combine(ciDirectory, "..", "timewarp-nuru-tests", "repl"));
Channel<string> keyChannel = Channel.CreateUnbounded<string>();
using CancellationTokenSource cancellationTokenSource = new(TimeSpan.FromMinutes(5));

await Cli.Wrap("script")
  .WithWorkingDirectory(replDirectory)
  .WithEnvironmentVariables(environmentVariablesBuilder => environmentVariablesBuilder.Set("TERM", "xterm-256color"))
  .WithArguments(["-q", "-e", "-c", "stty rows 24 cols 100 && exec dotnet run --no-cache --file repl-50-linux-shortcuts.cs -- --pty", "/dev/null"])
  .WithStandardInputPipe(PipeSource.Create(async (stream, cancellationToken) =>
  {
    await foreach (string input in keyChannel.Reader.ReadAllAsync(cancellationToken))
      await stream.WriteAsync(Encoding.ASCII.GetBytes(input), cancellationToken);
  }))
  .WithStandardOutputPipe(PipeTarget.Create(DriveAsync))
  .ExecuteAsync(cancellationTokenSource.Token);

async Task DriveAsync(Stream stream, CancellationToken cancellationToken)
{
  (string Keys, string Expected)[] common = [("x\u001a", ""), ("x\u0003", "")];
  (string Keys, string Expected)[] extended =
  [
    .. common,
    ("submit", "submit"), ("x\u001f", ""), ("ab\b", "a"),
    ("\ep", "first"), ("x\en", ""), ("\e.", "arg"), ("\em", "")
  ];
  byte[] buffer = new byte[4096];
  string pending = "";

  try
  {
    foreach (string profile in new[] { "Default", "Emacs", "Vi", "VSCode" })
    {
      (string Keys, string Expected)[] cases = profile is "Default" or "Emacs" ? extended : common;
      for (int index = 0; index < cases.Length; index++)
      {
        await ExpectAsync($"{profile}/{index}> ");
        (string input, string expected) = cases[index];
        if (input == "x\en")
        {
          await keyChannel.Writer.WriteAsync("x", cancellationToken);
          await ExpectAsync("> x");
          input = "\en";
        }

        await keyChannel.Writer.WriteAsync(input, cancellationToken);
        if (input.StartsWith('\e'))
          await ExpectAsync(input == "\em" ? "status" : "> " + expected);

        await keyChannel.Writer.WriteAsync(input == "submit" ? "\n" : "\r", cancellationToken);
        await ExpectAsync($"accepted[{expected}]");
      }

      await TimeWarpTerminal.Default.WriteLineAsync($"{profile} {cases.Length} passed");
    }
  }
  finally
  {
    keyChannel.Writer.TryComplete();
  }

  await stream.CopyToAsync(Stream.Null, cancellationToken);

  async Task ExpectAsync(string marker)
  {
    int position;
    while ((position = pending.IndexOf(marker, StringComparison.Ordinal)) < 0)
    {
      int count = await stream.ReadAsync(buffer, cancellationToken);
      if (count == 0)
        throw new EndOfStreamException($"Expected {marker} in {pending}");

      pending += Encoding.ASCII.GetString(buffer, 0, count);
      while (pending.Contains("\e[6n", StringComparison.Ordinal))
      {
        pending = pending.Remove(pending.IndexOf("\e[6n", StringComparison.Ordinal), 4);
        await keyChannel.Writer.WriteAsync("\e[1;1R", cancellationToken);
      }
    }

    pending = pending[(position + marker.Length)..];
    cancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(15));
  }
}
