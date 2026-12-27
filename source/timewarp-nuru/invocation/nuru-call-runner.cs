#region Purpose
// Run a daemon or MCP call locally and return the same result a forwarder would deliver.
#endregion

#region Design
// Keep handler output apart from rendered content so diagnostics cannot corrupt a structured result.
// The daemon returns exit 130 on cancellation. MCP propagates cancellation to the protocol handler.
// The argv path shares the call context and lease but opts into problem rendering only at app request.
// A renderer failure falls back to the original diagnostic. Observe renderer faults through the call context task.
#endregion

namespace TimeWarp.Nuru;

internal sealed class NuruCallRunner(NuruApp nuruApp, bool captureConsole, bool exclusiveCalls, bool propagateCancellation)
{
  internal Task<NuruForwardResult> RunArgsAsync(string[] args, string? workingDirectory, CancellationToken cancellationToken) =>
    RunCallAsync(workingDirectory, async (nuruCallContext, testTerminal) =>
    {
      int exitCode = await nuruApp.ExecuteAsync(args, nuruCallContext, cancellationToken).ConfigureAwait(false);
      return new NuruForwardResult(exitCode, testTerminal.Output, testTerminal.ErrorOutput);
    }, cancellationToken);

  internal Task<NuruForwardResult> InvokeAsync(string route, JsonElement arguments, string? workingDirectory, CancellationToken cancellationToken) =>
    RunCallAsync(workingDirectory, async (nuruCallContext, testTerminal) =>
    {
      if (!nuruApp.TryBind(route, arguments, out NuruBoundRequest? nuruBoundRequest, out NuruBindError? nuruBindError))
      {
        string bindText = await RenderProblemOrAsync(nuruCallContext, NuruProblems.FromBindError(nuruBindError), nuruBindError.Message).ConfigureAwait(false);
        return new NuruForwardResult(1, testTerminal.Output, testTerminal.ErrorOutput + bindText + "\n");
      }

      object? result = await nuruApp.InvokeAsync(nuruBoundRequest, nuruCallContext, cancellationToken).ConfigureAwait(false);
      using TestTerminal renderedTestTerminal = CreateCallTerminal();
      int exitCode = await nuruApp.RenderAsync(nuruBoundRequest, result, renderedTestTerminal, nuruCallContext).ConfigureAwait(false);
      return new NuruForwardResult(exitCode, testTerminal.Output, testTerminal.ErrorOutput + renderedTestTerminal.ErrorOutput, renderedTestTerminal.Output);
    }, cancellationToken, problemErrors: true);

  private async Task<NuruForwardResult> RunCallAsync(
    string? workingDirectory,
    Func<NuruCallContext, TestTerminal, Task<NuruForwardResult>> run,
    CancellationToken cancellationToken,
    bool problemErrors = false)
  {
    using TestTerminal testTerminal = CreateCallTerminal();
    string? directory = !string.IsNullOrEmpty(workingDirectory) && Directory.Exists(workingDirectory) ? workingDirectory : null;
    NuruCallContext nuruCallContext = new(testTerminal, directory) { CaptureConsole = captureConsole };
    async Task<NuruForwardResult> RunWithLeaseAsync()
    {
      NuruExclusiveLease nuruExclusiveLease = exclusiveCalls
        ? await NuruExclusiveLease.EnterAsync(nuruApp, nuruCallContext, cancellationToken).ConfigureAwait(false)
        : NuruExclusiveLease.EmptyNuruExclusiveLease;
      await using (nuruExclusiveLease.ConfigureAwait(false))
      {
        return await run(nuruCallContext, testTerminal).ConfigureAwait(false);
      }
    }

    Task<NuruForwardResult> call = RunWithLeaseAsync();
    await Task.WhenAny(call).ConfigureAwait(false);
    if (call.IsFaulted)
      return await FailureAsync(call.Exception.InnerException!).ConfigureAwait(false);

    try
    {
      return await call.ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      if (propagateCancellation)
        throw;

      return new NuruForwardResult(130, testTerminal.Output, testTerminal.ErrorOutput + "Error: the call was cancelled.\n");
    }
    catch (OperationCanceledException operationCanceledException)
    {
      return await FailureAsync(operationCanceledException).ConfigureAwait(false);
    }

    async Task<NuruForwardResult> FailureAsync(Exception exception)
    {
      string message = $"Error: {exception.Message}";
      if (problemErrors || nuruApp.ProblemRendererForErrors)
        message = await RenderProblemOrAsync(nuruCallContext, NuruProblems.FromException(exception), message).ConfigureAwait(false);
      return new NuruForwardResult(1, testTerminal.Output, testTerminal.ErrorOutput + message + "\n");
    }
  }

  private static TestTerminal CreateCallTerminal() => new() { SupportsColor = false, IsInteractive = false };

  private async Task<string> RenderProblemOrAsync(NuruCallContext nuruCallContext, SharedProblemDetails sharedProblemDetails, string fallback)
  {
    Task<string> render = nuruCallContext.RunAsync(() =>
      Task.FromResult(nuruApp.TryRenderProblem(sharedProblemDetails, out string? text) ? text.TrimEnd('\r', '\n') : fallback));
    await ((Task)render).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    return render.IsCompletedSuccessfully ? await render.ConfigureAwait(false) : fallback;
  }
}
