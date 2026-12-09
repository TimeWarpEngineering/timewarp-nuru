#region Purpose
// Error kinds and details reported when TryBind cannot bind a JSON object to a route.
#endregion

#region Design
// Bind failures are values, not exceptions: TryBind is a try-pattern so JSON-driven callers
// (daemon, MCP) get a machine-readable kind and key instead of parsing exception text. Message is
// already the user-facing "Error: ..." line, so the same text is printed in argv mode and
// returned in JSON mode.
// IsJsonMemberFailure and ForJsonMember are public for generated binders: they classify the
// failures System.Text.Json and converters raise per member, and strip the serializer's trailing
// Path/LineNumber noise from the message.
// IsJsonMemberFailure treats JsonException, NotSupportedException, InvalidOperationException and
// FormatException (a converter that parses text, such as a typed ID) as a value that does not bind;
// anything else propagates. The InvalidValue message names the member and, for a JsonException, the
// JSON path inside it (for example "operations: $[0].tool"), with no stack trace.
#endregion

namespace TimeWarp.Nuru;

public enum NuruBindErrorKind
{
  UnknownRoute,

  NotAnObject,

  UnknownKey,

  MissingValue,

  WrongType,

  InvalidValue,

  UnexpectedArgument
}

public sealed class NuruBindError
{
  public NuruBindError(NuruBindErrorKind nuruBindErrorKind, string? key, string message)
  {
    NuruBindErrorKind = nuruBindErrorKind;
    Key = key;
    Message = message;
  }

  public NuruBindErrorKind NuruBindErrorKind { get; }

  public string? Key { get; }

  public string Message { get; }

  public static bool IsJsonMemberFailure(Exception exception) =>
    exception is System.Text.Json.JsonException
      or NotSupportedException
      or InvalidOperationException
      or FormatException;

  public static NuruBindError ForJsonMember(string key, string pattern, Exception exception)
  {
    ArgumentNullException.ThrowIfNull(key);
    ArgumentNullException.ThrowIfNull(pattern);
    ArgumentNullException.ThrowIfNull(exception);

    string detail = exception.Message;
    string location = key;
    if (exception is System.Text.Json.JsonException { Path: { Length: > 0 } path })
    {
      location = $"{key}: {path}";

      int pathIndex = detail.IndexOf(" Path: ", StringComparison.Ordinal);
      if (pathIndex >= 0)
        detail = detail[..pathIndex];
    }

    return new NuruBindError(
      NuruBindErrorKind.InvalidValue,
      key,
      $"Error: Invalid value for '{key}' on '{pattern}'. {location}: {detail}");
  }

  public override string ToString() => Message;
}
