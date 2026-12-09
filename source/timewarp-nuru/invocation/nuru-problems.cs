#region Purpose
// The one mapping from a Nuru failure (a bind error, an escaped exception) to SharedProblemDetails, so an app's
// IResponseRenderer<SharedProblemDetails> shows those failures in the same format as its handlers' problems.
#endregion

#region Design
// Every bind failure is Type "Invalid" with Status 400; the NuruBindErrorKind and the key go into extension
// members, so a renderer keyed on Type sees one type for every input mistake. An escaped exception is Type
// "Faulted" with Status 500. Detail drops the CLI's "Error: " prefix: the renderer owns the presentation.
// McpHost and the daemon server always use the mapping when the app has a problem renderer (task 508-018);
// the CLI uses it only after UseProblemRendererForErrors().
// Invalid serves input errors that have no NuruBindErrorKind (a --json-args or argv value the app
// rejects): the kind extension is omitted when null. The key extension holds the parameter or option name.
#endregion

namespace TimeWarp.Nuru;

public static class NuruProblems
{
  public const string InvalidType = "Invalid";

  public const int InvalidStatus = 400;

  public const string FaultedType = "Faulted";

  public const int FaultedStatus = 500;

  public const string KindExtension = "kind";

  public const string KeyExtension = "key";

  private const string ErrorPrefix = "Error: ";

  public static SharedProblemDetails FromBindError(NuruBindError nuruBindError)
  {
    ArgumentNullException.ThrowIfNull(nuruBindError);
    return Invalid(nuruBindError.Message, nuruBindError.NuruBindErrorKind, nuruBindError.Key);
  }

  public static SharedProblemDetails Invalid(string message, NuruBindErrorKind? nuruBindErrorKind = null, string? key = null)
  {
    ArgumentNullException.ThrowIfNull(message);
    SharedProblemDetails sharedProblemDetails = new()
    {
      Type = InvalidType,
      Title = "Invalid arguments",
      Status = InvalidStatus,
      Detail = WithoutErrorPrefix(message)
    };
    if (nuruBindErrorKind is NuruBindErrorKind knownNuruBindErrorKind)
      sharedProblemDetails.Extensions[KindExtension] = knownNuruBindErrorKind.ToString();
    if (key is not null)
      sharedProblemDetails.Extensions[KeyExtension] = key;
    return sharedProblemDetails;
  }

  public static SharedProblemDetails FromException(Exception exception)
  {
    ArgumentNullException.ThrowIfNull(exception);
    return new SharedProblemDetails
    {
      Type = FaultedType,
      Title = "Unhandled error",
      Status = FaultedStatus,
      Detail = exception.Message
    };
  }

  private static string WithoutErrorPrefix(string message)
  {
    message = message.TrimEnd('\r', '\n');
    return message.StartsWith(ErrorPrefix, StringComparison.Ordinal) ? message[ErrorPrefix.Length..] : message;
  }
}
