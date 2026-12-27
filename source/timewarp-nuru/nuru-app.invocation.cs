#region Purpose
// NuruApp binding, invocation, rendering and problem/bind error reporting members.
#endregion

#region Design
// TryBind/InvokeAsync/RenderAsync give hosts (daemon, MCP) the same binding rules as
// --json-args without going through argv. Execution always flows through the generated
// InvocationExecutor, so these members stay AOT-safe and reuse the route's behaviors.
// InvokeAsync throws when the handler never ran, because an exit code alone cannot carry the
// failure to a caller that expects a result.
// Argument-error writers route through the problem renderer only when ProblemRendererForErrors is
// set, and otherwise write the plain message to stderr.
// Bind error and bound-request types are in separate files; this partial only orchestrates them.
// - TryBind: the route matches by ordinal comparison of the pattern. Keys match parameter and option
//   names exactly (ordinal) and unknown keys fail. Values must have the member's JSON kind; null is
//   accepted only for nullable members; repeated options and catch-alls take arrays; absent keys keep
//   the member's default; default(JsonElement) binds no arguments. The error message is what
//   --json-args prints. The binder is generated, so no reflection and AOT-safe.
// - InvokeAsync: runs the bound request with the CLI's configuration, services, command scope, behaviors
//   and handler, without writing the result. Returns the handler result boxed (the OneOf itself for a
//   OneOf<T, SharedProblemDetails> handler), null for void or Unit. Each call runs in its own
//   NuruCallContext, so calls may run concurrently with their own exit code and service scope. Handler
//   exceptions propagate. A request bound by another app throws ArgumentException.
// - RenderAsync: writes an InvokeAsync result as the CLI would (registered IResponseRenderer<T>, problem
//   details to stderr, otherwise the output strategy: raw text, ISO 8601, JSON). It runs in its own
//   context starting at exit code 0, so the exit code is the result's alone, never Environment.ExitCode.
//   The overload taking the call's NuruCallContext starts from the exit code the handler left there,
//   resolves relative paths against the call's directory, and stores the final code in call.ExitCode.
// - TryRenderProblem: uses the renderer the app's problem-returning handlers use; false when the app
//   has none; renderer exceptions propagate.
// - WriteArgumentError/WriteBindErrorAsync are for generated code. With UseProblemRendererForErrors()
//   and a problem renderer the error is rendered as NuruProblems.Invalid; otherwise the plain message
//   goes to stderr. UseVerbatimRendererOutput() writes rendered text with no added newline.
#endregion

namespace TimeWarp.Nuru;

public partial class NuruApp
{
  public bool TryBind(
    string route,
    JsonElement arguments,
    [NotNullWhen(true)] out NuruBoundRequest? nuruBoundRequest,
    [NotNullWhen(false)] out NuruBindError? nuruBindError)
  {
    ArgumentNullException.ThrowIfNull(route);
    NuruJsonBinder nuruJsonBinder = NuruJsonBinder ?? throw MissingGeneratedCode();
    if (nuruJsonBinder(route, arguments, out NuruBoundRequest? boundNuruBoundRequest, out NuruBindError? failureNuruBindError) && boundNuruBoundRequest is not null)
    {
      nuruBoundRequest = boundNuruBoundRequest;
      nuruBindError = null;
      return true;
    }

    nuruBoundRequest = null;
    nuruBindError = failureNuruBindError ?? new NuruBindError(NuruBindErrorKind.UnknownRoute, null, $"Error: Unknown route '{route}'.");
    return false;
  }

  public Task<object?> InvokeAsync(NuruBoundRequest nuruBoundRequest, CancellationToken cancellationToken = default) =>
    InvokeAsync(nuruBoundRequest, NuruCallContext.ForNestedCall(OwnTerminal), cancellationToken);

  public async Task<object?> InvokeAsync(NuruBoundRequest nuruBoundRequest, NuruCallContext nuruCallContext, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(nuruBoundRequest);
    ArgumentNullException.ThrowIfNull(nuruCallContext);
    Func<NuruApp, NuruInvocation, CancellationToken, Task<int>> executor = InvocationExecutor ?? throw MissingGeneratedCode();
    NuruInvocation nuruInvocation = new(nuruBoundRequest);
    int exitCode = await nuruCallContext.RunAsync(() => executor(this, nuruInvocation, cancellationToken)).ConfigureAwait(false);
    nuruCallContext.ExitCode = exitCode;
    if (!nuruInvocation.Dispatched)
    {
      throw new InvalidOperationException(
        $"'{nuruBoundRequest.Route}' exited with code {exitCode} before its handler ran. See the app's error output.");
    }

    return nuruInvocation.Result;
  }

  public Task<int> RenderAsync(NuruBoundRequest nuruBoundRequest, object? result, ITerminal terminal)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    NuruCallContext nuruCallContext = new(terminal, NuruCallContext.CurrentDirectory) { CaptureConsole = NuruCallContext.CurrentNuruCallContext?.CaptureConsole ?? false };
    return RenderInContextAsync(nuruBoundRequest, result, nuruCallContext);
  }

  public async Task<int> RenderAsync(NuruBoundRequest nuruBoundRequest, object? result, ITerminal terminal, NuruCallContext nuruCallContext)
  {
    ArgumentNullException.ThrowIfNull(terminal);
    ArgumentNullException.ThrowIfNull(nuruCallContext);
    NuruCallContext childNuruCallContext = new(terminal, nuruCallContext.WorkingDirectory)
    {
      CaptureConsole = nuruCallContext.CaptureConsole,
      HeldExclusiveGates = nuruCallContext.HeldExclusiveGates,
      ExitCode = nuruCallContext.ExitCode
    };
    int exitCode = await RenderInContextAsync(nuruBoundRequest, result, childNuruCallContext).ConfigureAwait(false);
    nuruCallContext.ExitCode = exitCode;
    return exitCode;
  }

  private Task<int> RenderInContextAsync(NuruBoundRequest nuruBoundRequest, object? result, NuruCallContext nuruCallContext)
  {
    ArgumentNullException.ThrowIfNull(nuruBoundRequest);
    Func<NuruApp, NuruInvocation, CancellationToken, Task<int>> executor = InvocationExecutor ?? throw MissingGeneratedCode();
    NuruInvocation nuruInvocation = new(nuruBoundRequest) { RenderTerminal = nuruCallContext.Terminal, Result = result };
    return nuruCallContext.RunAsync(() => executor(this, nuruInvocation, CancellationToken.None));
  }

  public bool TryRenderProblem(SharedProblemDetails sharedProblemDetails, [NotNullWhen(true)] out string? text)
  {
    ArgumentNullException.ThrowIfNull(sharedProblemDetails);
    text = ProblemRenderer?.Invoke(this, sharedProblemDetails);
    return text is not null;
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public void WriteArgumentError(string message, string? key) =>
    WriteArgumentError(message, NuruBindErrorKind.InvalidValue, key);

  [EditorBrowsable(EditorBrowsableState.Never)]
  public void WriteArgumentError(string message, NuruBindErrorKind nuruBindErrorKind, string? key)
  {
    if (!TryWriteProblemError(message, nuruBindErrorKind, key))
      Terminal.WriteErrorLine(message);
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Task WriteBindErrorAsync(string message, NuruBindErrorKind? nuruBindErrorKind, string? key)
  {
    if (TryWriteProblemError(message, nuruBindErrorKind, key))
      return Task.CompletedTask;

    return Terminal.WriteErrorLineAsync(message);
  }

  [EditorBrowsable(EditorBrowsableState.Never)]
  public Task WriteBindErrorAsync(NuruBindError nuruBindError)
  {
    ArgumentNullException.ThrowIfNull(nuruBindError);
    return WriteBindErrorAsync(nuruBindError.Message, nuruBindError.NuruBindErrorKind, nuruBindError.Key);
  }

  private bool TryWriteProblemError(string message, NuruBindErrorKind? nuruBindErrorKind, string? key)
  {
    if (!ProblemRendererForErrors || !TryRenderProblem(NuruProblems.Invalid(message, nuruBindErrorKind, key), out string? text))
      return false;

    if (VerbatimRendererOutput)
      Terminal.Error.Write(text);
    else
      Terminal.WriteErrorLine(text);
    return true;
  }
}
