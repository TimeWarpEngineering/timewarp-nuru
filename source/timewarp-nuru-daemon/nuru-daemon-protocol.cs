#region Purpose
// Wire format between a served app's CLI (or MCP host) and its server.
#endregion

#region Design
// One connection carries one request line and one response line, both UTF-8 JSON objects ended by
// '\n'. Written and read with Utf8JsonWriter / JsonDocument, so there is no reflection (AOT). The client
// keeps its side open until the response arrives; the server treats end of input before that as the
// client going away (Ctrl+C) and cancels the call.
//
// Requests: {"v":1,"op":"ping"} | {"v":1,"op":"stop"}
//   | {"v":1,"op":"run","args":[...],"cwd":"...","build":"..."}                      argv, matched by generated code
//   | {"v":1,"op":"invoke","route":"...","arguments":{...},"cwd":"...","build":"..."} JSON object for the public binder
// "build" is optional: when present the server refuses the call unless it is the server's own build id,
// so a call never runs on a server from another build even if one took the socket after the ping.
// Responses: {"ok":true,"exitCode":n,"stdout":"...","stderr":"...","rendered":"..."}
//   | {"ok":true,"name":"...","version":"...","build":"...","pid":n,"socket":"...","entry":"...","written":"..."} (ping)
// "entry" and "written" (the entry file and its UTC write time) let a person tell builds apart; a client
// reads them as empty from a server that predates them.
//   | {"ok":false,"error":"..."} | {"ok":false,"error":"...","notStarted":true}
// "notStarted":true confirms the handler never ran. Only the exact error "stopping" with this flag
// permits a retry on a replacement server. Other refusals include a build mismatch.
#endregion

namespace TimeWarp.Nuru.Daemon;

public sealed record NuruDaemonStatus(
  string Name,
  string Version,
  string BuildId,
  int ProcessId,
  string SocketPath,
  string EntryPath = "",
  string WriteTime = "")
{
  public string DescribeBuild() => NuruDaemonPaths.DescribeBuild(Version, EntryPath, WriteTime, BuildId);
}

internal static class NuruDaemonOperations
{
  public const string Ping = "ping";
  public const string Stop = "stop";
  public const string Run = "run";
  public const string Invoke = "invoke";
}

internal sealed record NuruDaemonRequest(string Operation, string? Route, string[]? Args, string? Arguments, string? WorkingDirectory, string? BuildId);

internal static class NuruDaemonProtocol
{
  public const int Version = 1;
  public const string Stopping = "stopping";

  public static byte[] EncodeSimpleRequest(string operation) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteNumber("v", Version);
    utf8JsonWriter.WriteString("op", operation);
  });

  public static byte[] EncodeRunRequest(IReadOnlyList<string> args, string workingDirectory, string? buildId = null) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteNumber("v", Version);
    utf8JsonWriter.WriteString("op", NuruDaemonOperations.Run);
    utf8JsonWriter.WriteStartArray("args");
    foreach (string arg in args)
      utf8JsonWriter.WriteStringValue(arg);
    utf8JsonWriter.WriteEndArray();
    utf8JsonWriter.WriteString("cwd", workingDirectory);
    if (buildId is not null)
      utf8JsonWriter.WriteString("build", buildId);
  });

  public static byte[] EncodeInvokeRequest(string route, string argumentsJson, string workingDirectory, string? buildId = null) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteNumber("v", Version);
    utf8JsonWriter.WriteString("op", NuruDaemonOperations.Invoke);
    utf8JsonWriter.WriteString("route", route);
    utf8JsonWriter.WritePropertyName("arguments");
    using (JsonDocument argumentsJsonDocument = JsonDocument.Parse(argumentsJson))
      argumentsJsonDocument.RootElement.WriteTo(utf8JsonWriter);
    utf8JsonWriter.WriteString("cwd", workingDirectory);
    if (buildId is not null)
      utf8JsonWriter.WriteString("build", buildId);
  });

  public static byte[] EncodeResult(NuruForwardResult nuruForwardResult) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteBoolean("ok", true);
    utf8JsonWriter.WriteNumber("exitCode", nuruForwardResult.ExitCode);
    utf8JsonWriter.WriteString("stdout", nuruForwardResult.Output);
    utf8JsonWriter.WriteString("stderr", nuruForwardResult.ErrorOutput);
    utf8JsonWriter.WriteString("rendered", nuruForwardResult.RenderedOutput);
  });

  public static byte[] EncodeStatus(NuruDaemonStatus nuruDaemonStatus) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteBoolean("ok", true);
    utf8JsonWriter.WriteString("name", nuruDaemonStatus.Name);
    utf8JsonWriter.WriteString("version", nuruDaemonStatus.Version);
    utf8JsonWriter.WriteString("build", nuruDaemonStatus.BuildId);
    utf8JsonWriter.WriteNumber("pid", nuruDaemonStatus.ProcessId);
    utf8JsonWriter.WriteString("socket", nuruDaemonStatus.SocketPath);
    utf8JsonWriter.WriteString("entry", nuruDaemonStatus.EntryPath);
    utf8JsonWriter.WriteString("written", nuruDaemonStatus.WriteTime);
  });

  public static byte[] EncodeOk() => Encode(utf8JsonWriter => utf8JsonWriter.WriteBoolean("ok", true));

  public static byte[] EncodeError(string message, bool notStarted = false) => Encode(utf8JsonWriter =>
  {
    utf8JsonWriter.WriteBoolean("ok", false);
    utf8JsonWriter.WriteString("error", message);
    if (notStarted)
      utf8JsonWriter.WriteBoolean("notStarted", true);
  });

  public static NuruDaemonRequest? DecodeRequest(string line, out string? error)
  {
    error = null;
    try
    {
      using JsonDocument jsonDocument = JsonDocument.Parse(line);
      JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != JsonValueKind.Object)
      {
        error = "The request is not a JSON object.";
        return null;
      }

      if (!root.TryGetProperty("v", out JsonElement version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int v) || v != Version)
      {
        error = $"Unsupported protocol version; this server speaks version {Version.ToString(CultureInfo.InvariantCulture)}.";
        return null;
      }

      string? operation = GetString(root, "op");
      if (operation is null)
      {
        error = "The request has no 'op'.";
        return null;
      }

      string[]? args = null;
      if (root.TryGetProperty("args", out JsonElement argsElement) && argsElement.ValueKind == JsonValueKind.Array)
      {
        if (argsElement.EnumerateArray().Any(static item => item.ValueKind != JsonValueKind.String))
        {
          error = "Each argument must be a string.";
          return null;
        }

        args = [.. argsElement.EnumerateArray().Select(static item => item.GetString()!)];
      }

      string? arguments = root.TryGetProperty("arguments", out JsonElement argumentsElement)
        ? argumentsElement.GetRawText()
        : null;

      return new NuruDaemonRequest(operation, GetString(root, "route"), args, arguments, GetString(root, "cwd"), GetString(root, "build"));
    }
    catch (JsonException jsonException)
    {
      error = "The request is not valid JSON: " + jsonException.Message;
      return null;
    }
  }

  public static NuruForwardResult DecodeResult(string line) => DecodeResult(line, out _);

  public static NuruForwardResult DecodeResult(string line, out bool stopping)
  {
    stopping = false;
    using JsonDocument jsonDocument = JsonDocument.Parse(line);
    JsonElement root = jsonDocument.RootElement;
    if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("ok", out JsonElement ok) && ok.ValueKind == JsonValueKind.False
      && root.TryGetProperty("notStarted", out JsonElement notStarted) && notStarted.ValueKind == JsonValueKind.True)
    {
      stopping = GetString(root, "error") == Stopping;
      return NuruForwardResult.NotStarted($"Error: {GetString(root, "error") ?? "The server refused the request."}\n");
    }

    ThrowIfError(root);
    if (!root.TryGetProperty("exitCode", out JsonElement code) || code.ValueKind != JsonValueKind.Number || !code.TryGetInt32(out int exitCode))
      throw new NuruDaemonException("The server returned no valid exit code.");

    return new NuruForwardResult(
      exitCode,
      GetString(root, "stdout") ?? "",
      GetString(root, "stderr") ?? "",
      GetString(root, "rendered") ?? "");
  }

  public static NuruDaemonStatus DecodeStatus(string line)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(line);
    JsonElement root = jsonDocument.RootElement;
    ThrowIfError(root);
    return new NuruDaemonStatus(
      GetString(root, "name") ?? "",
      GetString(root, "version") ?? "",
      GetString(root, "build") ?? "",
      root.TryGetProperty("pid", out JsonElement pid) && pid.ValueKind == JsonValueKind.Number && pid.TryGetInt32(out int processId) ? processId : 0,
      GetString(root, "socket") ?? "",
      GetString(root, "entry") ?? "",
      GetString(root, "written") ?? "");
  }

  public static void DecodeOk(string line)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(line);
    ThrowIfError(jsonDocument.RootElement);
  }

  private static void ThrowIfError(JsonElement root)
  {
    if (root.ValueKind != JsonValueKind.Object)
      throw new NuruDaemonException("The server response is not an object.");

    if (root.TryGetProperty("ok", out JsonElement ok) && ok.ValueKind == JsonValueKind.True)
      return;

    throw new NuruDaemonException(GetString(root, "error") ?? "The server returned an error.");
  }

  private static string? GetString(JsonElement root, string name) =>
    root.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
      ? value.GetString()
      : null;

  private static byte[] Encode(Action<Utf8JsonWriter> writeMembers)
  {
    ArrayBufferWriter<byte> arrayBufferWriter = new();
    using (Utf8JsonWriter utf8JsonWriter = new(arrayBufferWriter))
    {
      utf8JsonWriter.WriteStartObject();
      writeMembers(utf8JsonWriter);
      utf8JsonWriter.WriteEndObject();
    }

    arrayBufferWriter.Write("\n"u8);
    return arrayBufferWriter.WrittenSpan.ToArray();
  }
}

public sealed class NuruDaemonException : Exception
{
  public NuruDaemonException()
  {
  }

  public NuruDaemonException(string message) : base(message)
  {
  }

  public NuruDaemonException(string message, Exception innerException) : base(message, innerException)
  {
  }
}
