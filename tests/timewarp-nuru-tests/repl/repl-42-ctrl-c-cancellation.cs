#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins Ctrl+C cancellation of in-flight REPL commands (task 454-017, M15).
#endregion

#region Design
// Tests for Ctrl+C cancellation of in-flight REPL commands (Task 454-017, M15).
// Semantics: Ctrl+C cancels the RUNNING command (REPL survives, re-prompts); Ctrl+C never
// exits the REPL (use `exit` / Ctrl+D); external-token cancellation still unwinds the loop.
//
// Handlers reference static fields (not captured locals) because the source generator
// lifts delegate bodies into generated code (H002).
// Handler methods reference statics, which is safe for generator lifting.
// Ctrl+C is fired only once the command is genuinely in flight (handshake, no sleeps), so the tests are
// deterministic.
// Ctrl+C once exited the REPL after the current iteration. It must cancel only the running command and keep
// the REPL alive.
// A second Ctrl+C against an already cancelled command must be a harmless no-op.
// The external token (host shutdown) must still unwind the REPL; the Ctrl+C conversion applies only to the
// per-command token.
// A handler throwing TaskCanceledException with no token cancelled (for example an HttpClient timeout) is an
// ordinary failure and must not be labeled "Command cancelled".
// With ContinueOnError false, user cancellation is not a failure and the REPL must survive it.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.ReplTests.CtrlCCancellation
{

[TestTag("REPL")]
[TestTag("Cancellation")]
public class CtrlCCancellationTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CtrlCCancellationTests>();

  private static TestTerminal? Terminal;
  private static TaskCompletionSource CommandStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public static Task Setup()
  {
    Terminal = new TestTerminal();
    CommandStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    return Task.CompletedTask;
  }

  public static Task CleanUp()
  {
    Terminal?.Dispose();
    Terminal = null;
    return Task.CompletedTask;
  }

  internal static async Task<string> HangHandler(CancellationToken cancellationToken)
  {
    CommandStarted.TrySetResult();
    await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
    return "HANG-COMPLETED";
  }

  internal static string FirstWithCtrlC()
  {
    Terminal!.SimulateCancelKeyPress();
    return "FIRST-RAN";
  }

  internal static string FirstWithDoubleCtrlC()
  {
    Terminal!.SimulateCancelKeyPress();
    Terminal!.SimulateCancelKeyPress();
    return "FIRST-RAN";
  }

  internal static string ThrowUnrelatedTimeout() =>
    throw new TaskCanceledException("simulated HttpClient timeout");

  public static async Task Ctrl_c_cancels_in_flight_command_and_repl_survives()
  {
    Terminal!.QueueLine("hang");
    Terminal.QueueLine("after");
    Terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("hang")
        .WithHandler(HangHandler)
        .AsCommand()
        .Done()
      .Map("after")
        .WithHandler(() => "AFTER-RAN")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    Task<int> repl = app.RunAsync(["--interactive"]);
    await CommandStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
    Terminal.SimulateCancelKeyPress();

    await repl.WaitAsync(TimeSpan.FromSeconds(10));

    Terminal.ErrorOutput.ShouldContain("Command cancelled", customMessage: "Ctrl+C must cancel the in-flight command");
    Terminal.OutputContains("HANG-COMPLETED").ShouldBeFalse("the hung command must not run to completion");
    Terminal.OutputContains("AFTER-RAN").ShouldBeTrue("the REPL must survive Ctrl+C and run the next command");
  }

  public static async Task Ctrl_c_does_not_exit_the_repl_loop()
  {
    Terminal!.QueueLine("first");
    Terminal.QueueLine("second");
    Terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("first")
        .WithHandler(FirstWithCtrlC)
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "SECOND-RAN")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    await app.RunAsync(["--interactive"]).WaitAsync(TimeSpan.FromSeconds(10));

    Terminal.OutputContains("FIRST-RAN").ShouldBeTrue("sanity: first command ran");
    Terminal.OutputContains("SECOND-RAN").ShouldBeTrue("Ctrl+C must not exit the REPL loop");
  }

  public static async Task Double_ctrl_c_is_a_no_op_and_repl_continues()
  {
    Terminal!.QueueLine("first");
    Terminal.QueueLine("second");
    Terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("first")
        .WithHandler(FirstWithDoubleCtrlC)
        .AsCommand()
        .Done()
      .Map("second")
        .WithHandler(() => "SECOND-RAN")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    await app.RunAsync(["--interactive"]).WaitAsync(TimeSpan.FromSeconds(10));

    Terminal.OutputContains("SECOND-RAN").ShouldBeTrue("double Ctrl+C must not exit or crash the REPL");
  }

  public static async Task External_token_cancellation_still_exits_loop()
  {
    using CancellationTokenSource externalCts = new();

    Terminal!.QueueLine("hang");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("hang")
        .WithHandler(HangHandler)
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    Task repl = app.RunReplAsync(externalCts.Token);
    await CommandStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
    await externalCts.CancelAsync();

    await Should.ThrowAsync<OperationCanceledException>(async () =>
      await repl.WaitAsync(TimeSpan.FromSeconds(10)));
  }

  public static async Task Unrelated_timeout_oce_is_a_command_failure_not_a_cancellation()
  {
    Terminal!.QueueLine("timeout");
    Terminal.QueueLine("after");
    Terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("timeout")
        .WithHandler(ThrowUnrelatedTimeout)
        .AsCommand()
        .Done()
      .Map("after")
        .WithHandler(() => "AFTER-RAN")
        .AsCommand()
        .Done()
      .AddRepl(options => { options.EnableColors = false; options.PersistHistory = false; })
      .Build();

    await app.RunAsync(["--interactive"]).WaitAsync(TimeSpan.FromSeconds(10));

    Terminal.ErrorOutput.Contains("Command cancelled", StringComparison.Ordinal)
      .ShouldBeFalse("an unrelated OCE must not be reported as a user cancellation");
    Terminal.ErrorOutput.ShouldContain("simulated HttpClient timeout");
    Terminal.OutputContains("AFTER-RAN").ShouldBeTrue("the REPL must survive the failed command");
  }

  public static async Task Cancelled_command_does_not_trip_continue_on_error_teardown()
  {
    Terminal!.QueueLine("hang");
    Terminal.QueueLine("after");
    Terminal.QueueLine("exit");

    NuruApp app = NuruApp.CreateBuilder()
      .UseTerminal(Terminal)
      .Map("hang")
        .WithHandler(HangHandler)
        .AsCommand()
        .Done()
      .Map("after")
        .WithHandler(() => "AFTER-RAN")
        .AsCommand()
        .Done()
      .AddRepl(options =>
      {
        options.EnableColors = false;
        options.PersistHistory = false;
        options.ContinueOnError = false;
      })
      .Build();

    Task<int> repl = app.RunAsync(["--interactive"]);
    await CommandStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
    Terminal.SimulateCancelKeyPress();
    await repl.WaitAsync(TimeSpan.FromSeconds(10));

    Terminal.OutputContains("AFTER-RAN")
      .ShouldBeTrue("cancellation must not trigger ContinueOnError teardown");
  }
}

}
