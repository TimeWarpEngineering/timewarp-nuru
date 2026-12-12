#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

#region Purpose
// Pins the three CLI failure behaviors from task 591-005: argument errors on stderr, a handler
// exception that returns 1, and Ctrl+C that cancels the handler token.
#endregion

#region Design
// Handlers reference static fields (not captured locals) because the source generator lifts delegate
// bodies into generated code. Each test builds its own app in the same method as RunAsync, which is
// what the generator intercepts. ExecuteAsync is the host path and still lets a handler exception
// propagate. A handler that ignores the token is released after the assertion so the test does not
// leave it waiting. Setup() resets the static completion sources before each method so a later
// Ctrl+C test does not observe a prior TrySetResult. SimulateCancelKeyPress runs TryArm on this
// thread; a cooperating handler can finish during Cancel(), so RunCliAsync must not throw
// ObjectDisposedException from that callback.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarp.Nuru.Tests.Routing
{

[TestTag("Routing")]
[TestTag("Cancellation")]
public class CliFailureTests
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<CliFailureTests>();

  private static TaskCompletionSource CommandStartedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private static TaskCompletionSource GateTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private static TaskCompletionSource HandlerFinishedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
  private static bool TokenWasCancelled;

  public static Task Setup()
  {
    CommandStartedTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    GateTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    HandlerFinishedTaskCompletionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    TokenWasCancelled = false;
    return Task.CompletedTask;
  }

  internal static async Task CancellableHandler(CancellationToken cancellationToken)
  {
    CommandStartedTaskCompletionSource.TrySetResult();
    await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
  }

  internal static async Task IgnoreCancellationHandler(CancellationToken cancellationToken)
  {
    CommandStartedTaskCompletionSource.TrySetResult();
    await GateTaskCompletionSource.Task.ConfigureAwait(false);
    TokenWasCancelled = cancellationToken.IsCancellationRequested;
    HandlerFinishedTaskCompletionSource.TrySetResult();
  }

  internal static int ThrowHandler() =>
    throw new InvalidOperationException("handler failed");

  internal static int ThrowUnrelatedCancellation() =>
    throw new TaskCanceledException("simulated timeout");

  public static async Task Should_write_an_invalid_option_value_to_stderr()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("set --count {count:int}")
        .WithHandler((int count) => $"count:{count}")
        .AsCommand()
        .Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["set", "--count", "bogus"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("Error: Invalid value 'bogus' for option '--count'").ShouldBeTrue();
    testTerminal.OutputContains("Error:").ShouldBeFalse();
    testTerminal.OutputContains("count:").ShouldBeFalse();
  }

  public static async Task Should_return_1_when_a_handler_throws()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("boom").WithHandler(ThrowHandler).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["boom"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("handler failed").ShouldBeTrue();
    testTerminal.ErrorContains("at TimeWarp").ShouldBeFalse();
    testTerminal.OutputContains("handler failed").ShouldBeFalse();
  }

  public static async Task Should_let_a_handler_exception_escape_execute_async()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("boom").WithHandler(ThrowHandler).AsCommand().Done()
      .Build();

    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>(
      async () => await nuruApp.ExecuteAsync(["boom"]));

    invalidOperationException.Message.ShouldContain("handler failed");
  }

  public static async Task Should_return_1_for_an_unrelated_task_cancellation()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("timeout").WithHandler(ThrowUnrelatedCancellation).AsCommand().Done()
      .Build();

    int exitCode = await nuruApp.RunAsync(["timeout"]);

    exitCode.ShouldBe(1);
    testTerminal.ErrorContains("simulated timeout").ShouldBeTrue();
  }

  public static async Task Should_cancel_the_handler_token_on_ctrl_c()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("hang").WithHandler(CancellableHandler).AsCommand().Done()
      .Build();

    Task<int> run = nuruApp.RunAsync(["hang"]);
    await CommandStartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
    testTerminal.SimulateCancelKeyPress();

    int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(10));
    exitCode.ShouldBe(130);
  }

  public static async Task Should_return_130_when_the_handler_ignores_ctrl_c_until_the_timeout()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ignore").WithHandler(IgnoreCancellationHandler).AsCommand().Done()
      .Build();
    nuruApp.ProcessTerminationTimeout = TimeSpan.FromMilliseconds(200);

    try
    {
      Task<int> run = nuruApp.RunAsync(["ignore"]);
      await CommandStartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
      testTerminal.SimulateCancelKeyPress();

      int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(10));
      exitCode.ShouldBe(130);
      GateTaskCompletionSource.Task.IsCompleted.ShouldBeFalse();
    }
    finally
    {
      GateTaskCompletionSource.TrySetResult();
    }

    await HandlerFinishedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
    TokenWasCancelled.ShouldBeTrue();
  }

  public static async Task Should_not_cancel_when_process_termination_timeout_is_null()
  {
    using TestTerminal testTerminal = new();
    NuruApp nuruApp = NuruApp.CreateBuilder()
      .UseTerminal(testTerminal)
      .Map("ignore").WithHandler(IgnoreCancellationHandler).AsCommand().Done()
      .Build();
    nuruApp.ProcessTerminationTimeout = null;

    try
    {
      Task<int> run = nuruApp.RunAsync(["ignore"]);
      await CommandStartedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
      testTerminal.SimulateCancelKeyPress();
      run.IsCompleted.ShouldBeFalse();
      GateTaskCompletionSource.TrySetResult();

      int exitCode = await run.WaitAsync(TimeSpan.FromSeconds(10));
      exitCode.ShouldBe(0);
    }
    finally
    {
      GateTaskCompletionSource.TrySetResult();
    }

    await HandlerFinishedTaskCompletionSource.Task.WaitAsync(TimeSpan.FromSeconds(10));
    TokenWasCancelled.ShouldBeFalse();
  }
}

}
