#region Purpose
// OTLP/HTTP protobuf trace decoding for the telemetry proof: OtlpTraces reads spans and
// ProtoReader walks the protobuf wire format. Included by proof.cs via #:include.
#endregion

static class OtlpTraces
{
  internal static List<ProofSpan> Read(byte[] payload)
  {
    List<ProofSpan> spans = [];
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 1 && wire == 2)
      {
        ReadResourceSpans(protoReader.ReadBytes(), spans);
      }
      else
      {
        protoReader.Skip(wire);
      }
    }

    return spans;
  }

  private static void ReadResourceSpans(byte[] payload, List<ProofSpan> spans)
  {
    string serviceName = "";
    ProtoReader protoReader = new(payload);
    List<byte[]> scopes = [];
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 1 && wire == 2)
      {
        serviceName = ReadServiceName(protoReader.ReadBytes());
      }
      else if (field == 2 && wire == 2)
      {
        scopes.Add(protoReader.ReadBytes());
      }
      else
      {
        protoReader.Skip(wire);
      }
    }

    foreach (byte[] scope in scopes)
    {
      ReadScopeSpans(scope, serviceName, spans);
    }
  }

  private static string ReadServiceName(byte[] payload)
  {
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 1 && wire == 2)
      {
        Dictionary<string, string> attributes = ReadKeyValue(protoReader.ReadBytes());
        if (string.Equals(attributes.GetValueOrDefault("key"), "service.name", StringComparison.Ordinal))
        {
          return attributes.GetValueOrDefault("value") ?? "";
        }
      }
      else
      {
        protoReader.Skip(wire);
      }
    }

    return "";
  }

  private static void ReadScopeSpans(byte[] payload, string serviceName, List<ProofSpan> spans)
  {
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 2 && wire == 2)
      {
        spans.Add(ReadSpan(protoReader.ReadBytes(), serviceName));
      }
      else
      {
        protoReader.Skip(wire);
      }
    }
  }

  private static ProofSpan ReadSpan(byte[] payload, string serviceName)
  {
    string name = "";
    string traceId = "";
    string spanId = "";
    string parentSpanId = "";
    Dictionary<string, string> attributes = [];
    int statusCode = 0;
    string statusMessage = "";
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      switch (field)
      {
        case 1 when wire == 2:
          traceId = Convert.ToHexString(protoReader.ReadBytes()).ToLowerInvariant();
          break;
        case 2 when wire == 2:
          spanId = Convert.ToHexString(protoReader.ReadBytes()).ToLowerInvariant();
          break;
        case 4 when wire == 2:
          parentSpanId = Convert.ToHexString(protoReader.ReadBytes()).ToLowerInvariant();
          break;
        case 5 when wire == 2:
          name = Encoding.UTF8.GetString(protoReader.ReadBytes());
          break;
        case 9 when wire == 2:
          Dictionary<string, string> attribute = ReadKeyValue(protoReader.ReadBytes());
          if (attribute.TryGetValue("key", out string? key) && attribute.TryGetValue("value", out string? value))
          {
            attributes[key] = value;
          }

          break;
        case 15 when wire == 2:
          (statusCode, statusMessage) = ReadStatus(protoReader.ReadBytes());
          break;
        default:
          protoReader.Skip(wire);
          break;
      }
    }

    return new ProofSpan
    {
      Name = name,
      TraceId = traceId,
      SpanId = spanId,
      ParentSpanId = parentSpanId,
      ServiceName = serviceName,
      StatusCode = statusCode,
      StatusMessage = statusMessage,
      Attributes = attributes,
    };
  }

  private static (int Code, string Message) ReadStatus(byte[] payload)
  {
    int code = 0;
    string message = "";
    bool sawCode = false;
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 2 && wire == 2)
      {
        message = Encoding.UTF8.GetString(protoReader.ReadBytes());
      }
      else if (field == 3 && wire == 0)
      {
        code = (int)protoReader.ReadVarint();
        sawCode = true;
      }
      else if (field == 1 && wire == 0 && !sawCode)
      {
        code = (int)protoReader.ReadVarint();
      }
      else
      {
        protoReader.Skip(wire);
      }
    }

    return (code, message);
  }

  private static Dictionary<string, string> ReadKeyValue(byte[] payload)
  {
    Dictionary<string, string> result = [];
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 1 && wire == 2)
      {
        result["key"] = Encoding.UTF8.GetString(protoReader.ReadBytes());
      }
      else if (field == 2 && wire == 2)
      {
        result["value"] = ReadAny(protoReader.ReadBytes());
      }
      else
      {
        protoReader.Skip(wire);
      }
    }

    return result;
  }

  private static string ReadAny(byte[] payload)
  {
    ProtoReader protoReader = new(payload);
    while (protoReader.Remaining > 0)
    {
      (int field, int wire) = protoReader.ReadTag();
      if (field == 1 && wire == 2)
      {
        return Encoding.UTF8.GetString(protoReader.ReadBytes());
      }

      if (field == 3 && wire == 0)
      {
        return protoReader.ReadVarint().ToString(CultureInfo.InvariantCulture);
      }

      if (field == 2 && wire == 0)
      {
        return protoReader.ReadVarint() == 0 ? "false" : "true";
      }

      protoReader.Skip(wire);
    }

    return "";
  }
}

sealed class ProtoReader
{
  private readonly byte[] Buffer;
  private int Offset;

  internal ProtoReader(byte[] buffer)
  {
    Buffer = buffer;
  }

  internal int Remaining => Buffer.Length - Offset;

  internal (int Field, int Wire) ReadTag()
  {
    int tag = (int)ReadVarint();
    return (tag >> 3, tag & 7);
  }

  internal ulong ReadVarint()
  {
    ulong result = 0;
    int shift = 0;
    while (true)
    {
      byte next = Buffer[Offset++];
      result |= (ulong)(next & 0x7F) << shift;
      if ((next & 0x80) == 0)
      {
        return result;
      }

      shift += 7;
    }
  }

  internal byte[] ReadBytes()
  {
    int length = (int)ReadVarint();
    byte[] slice = Buffer[Offset..(Offset + length)];
    Offset += length;
    return slice;
  }

  internal void Skip(int wire)
  {
    switch (wire)
    {
      case 0:
        ReadVarint();
        break;
      case 1:
        Offset += 8;
        break;
      case 2:
        ReadBytes();
        break;
      case 5:
        Offset += 4;
        break;
      default:
        throw new InvalidOperationException($"Unsupported protobuf wire type {wire}.");
    }
  }
}
