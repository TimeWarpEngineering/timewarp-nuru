#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)timewarp-nuru/timewarp-nuru.csproj

// ═══════════════════════════════════════════════════════════════════════════════
// FLUENT DSL - EXCEPTION HANDLING PIPELINE MIDDLEWARE
// ═══════════════════════════════════════════════════════════════════════════════
//
// This sample demonstrates consistent exception handling using Fluent DSL
// with TimeWarp.Nuru's INuruBehavior pattern.
//
// DSL: Fluent API with .AddBehavior()
//
// EXCEPTION CATEGORIES:
//   - ValidationException: User input validation errors (show message)
//   - UnauthorizedAccessException: Permission errors (show message)
//   - ArgumentException: Invalid arguments (show message)
//   - All others: Unexpected errors (hide details from user)
//
// BEHAVIOR EXECUTION ORDER:
//   LoggingBehavior wraps ExceptionHandlingBehavior wraps Handler
//   Exceptions bubble up: Handler → ExceptionHandling (catches) → Logging (catches)
//
// RUN THIS SAMPLE:
//   ./fluent-pipeline-exception.cs error validation
//   ./fluent-pipeline-exception.cs error auth
//   ./fluent-pipeline-exception.cs error argument
//   ./fluent-pipeline-exception.cs error unknown
// ═══════════════════════════════════════════════════════════════════════════════

using System.ComponentModel.DataAnnotations;
using TimeWarp.Nuru;
using static System.Console;

NuruApp app = NuruApp.CreateBuilder()
  // Register behaviors - execute in order (first = outermost)
  .AddBehavior(typeof(LoggingBehavior))
  .AddBehavior(typeof(ExceptionHandlingBehavior))
  // Error command to demonstrate exception handling behavior
  .Map("error {errorType}")
    .WithDescription("Throw different exception types (validation, auth, argument, unknown)")
    .WithHandler((string errorType) =>
    {
      WriteLine($"Attempting operation that will throw: {errorType}");

      throw errorType.ToLowerInvariant() switch
      {
        "validation" => new ValidationException("Email address is not in a valid format"),
        "auth" => new UnauthorizedAccessException("You do not have permission to perform this action"),
        "argument" => new ArgumentException("The provided value is out of range", "errorType"),
        "unknown" or _ => new InvalidOperationException("An unexpected internal error occurred")
      };
    })
    .Done()
  .Build();

return await app.RunAsync(args);

// =============================================================================
// PIPELINE BEHAVIORS
// =============================================================================

/// <summary>
/// Logging behavior that logs request entry and errors.
/// Registered first (outermost) - catches exceptions after ExceptionHandlingBehavior.
/// </summary>
public sealed class LoggingBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Handling {behaviorContext.CommandName}");

    try
    {
      await proceed();
      WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Completed {behaviorContext.CommandName}");
    }
    catch (Exception ex)
    {
      // Log the error details (runs after ExceptionHandlingBehavior displays user message)
      Error.WriteLine($"[PIPELINE] [{behaviorContext.CorrelationId[..8]}] Error in {behaviorContext.CommandName}: {ex.GetType().Name}");
      throw;
    }
  }
}

/// <summary>
/// Exception handling behavior that provides user-friendly error messages.
/// Registered last (innermost) - catches exceptions first and displays friendly messages.
/// </summary>
public sealed class ExceptionHandlingBehavior : INuruBehavior
{
  public async ValueTask HandleAsync(BehaviorContext behaviorContext, Func<ValueTask> proceed)
  {
    try
    {
      await proceed();
    }
    catch (Exception exception)
    {
      // Categorize and display user-friendly messages
      string message = exception switch
      {
        ValidationException ex => $"Validation error: {ex.Message}",
        UnauthorizedAccessException ex => $"Access denied: {ex.Message}",
        ArgumentException ex => $"Invalid argument: {ex.Message}",
        _ => "Error: An unexpected error occurred. See logs for details."
      };

      Error.WriteLine($"[EXCEPTION] {message}");
      throw;  // Re-throw to let outer behaviors and framework handle it
    }
  }
}
