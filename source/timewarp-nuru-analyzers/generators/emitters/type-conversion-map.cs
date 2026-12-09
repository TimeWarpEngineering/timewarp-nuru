#region Purpose
// Compile-time map from built-in type names to their conversion code, kept in parity with the runtime
// DefaultTypeConverters.
#endregion

#region Design
// - Type names match case-insensitively across C# keywords, CLR names and PascalCase names; changes must stay
//   in parity with the runtime DefaultTypeConverters.
// - `char` converts only a one-character input.
// - Uri, FileInfo and DirectoryInfo have no TryParse; the map returns null so callers use their special-case
//   handling.
// - `Version.TryParse` yields `Version?`; the generated file disables nullable warnings, as for IPAddress.
// - A `string` constraint needs no conversion and binds as an untyped `{name}` does.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class TypeConversionMap
{
  public static (string ClrType, string TryParseCondition)? GetBuiltInTryConversion(string constraint, string inputVarName, string outputVarName)
  {
    return constraint.ToLowerInvariant() switch
    {
      "int" or "int32" => ("int", $"int.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "long" or "int64" => ("long", $"long.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "short" or "int16" => ("short", $"short.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "byte" => ("byte", $"byte.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "sbyte" => ("sbyte", $"sbyte.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "ushort" or "uint16" => ("ushort", $"ushort.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "uint" or "uint32" => ("uint", $"uint.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "ulong" or "uint64" => ("ulong", $"ulong.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "float" or "single" => ("float", $"float.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Float | global::System.Globalization.NumberStyles.AllowThousands, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "double" => ("double", $"double.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Float | global::System.Globalization.NumberStyles.AllowThousands, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "decimal" => ("decimal", $"decimal.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Number, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "bool" or "boolean" => ("bool", $"global::TimeWarp.Nuru.BooleanConverter.TryParse({inputVarName}, out {outputVarName})"),
      "char" => ("char", $"({inputVarName}.Length == 1 && ({outputVarName} = {inputVarName}[0]) == {outputVarName})"),

      "guid" => ("global::System.Guid", $"global::System.Guid.TryParse({inputVarName}, out {outputVarName})"),
      "datetime" => ("global::System.DateTime", $"global::System.DateTime.TryParse({inputVarName}, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out {outputVarName})"),
      "datetimeoffset" => ("global::System.DateTimeOffset", $"global::System.DateTimeOffset.TryParse({inputVarName}, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out {outputVarName})"),
      "timespan" => ("global::System.TimeSpan", $"global::System.TimeSpan.TryParse({inputVarName}, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),
      "dateonly" => ("global::System.DateOnly", $"global::System.DateOnly.TryParse({inputVarName}, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out {outputVarName})"),
      "timeonly" => ("global::System.TimeOnly", $"global::System.TimeOnly.TryParse({inputVarName}, global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.DateTimeStyles.None, out {outputVarName})"),
      "ipaddress" => ("global::System.Net.IPAddress", $"global::System.Net.IPAddress.TryParse({inputVarName}, out {outputVarName})"),
      "version" => ("global::System.Version", $"global::System.Version.TryParse({inputVarName}, out {outputVarName})"),
      "biginteger" => ("global::System.Numerics.BigInteger", $"global::System.Numerics.BigInteger.TryParse({inputVarName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture, out {outputVarName})"),

      "uri" or "fileinfo" or "directoryinfo" => null,

      _ => null
    };
  }

  [Obsolete("Use GetBuiltInTryConversion for safer parsing that doesn't throw exceptions")]
  public static (string ClrType, string ParseExpr)? GetBuiltInConversion(string constraint, string varName)
  {
    return constraint.ToLowerInvariant() switch
    {
      "int" or "int32" => ("int", $"int.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "long" or "int64" => ("long", $"long.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "short" or "int16" => ("short", $"short.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "byte" => ("byte", $"byte.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "sbyte" => ("sbyte", $"sbyte.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "ushort" or "uint16" => ("ushort", $"ushort.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "uint" or "uint32" => ("uint", $"uint.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "ulong" or "uint64" => ("ulong", $"ulong.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "float" or "single" => ("float", $"float.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "double" => ("double", $"double.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "decimal" => ("decimal", $"decimal.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "bool" or "boolean" => ("bool", $"bool.Parse({varName})"),
      "char" => ("char", $"{varName}[0]"),

      "guid" => ("global::System.Guid", $"global::System.Guid.Parse({varName})"),
      "datetime" => ("global::System.DateTime", $"global::System.DateTime.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "timespan" => ("global::System.TimeSpan", $"global::System.TimeSpan.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "dateonly" => ("global::System.DateOnly", $"global::System.DateOnly.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "timeonly" => ("global::System.TimeOnly", $"global::System.TimeOnly.Parse({varName}, global::System.Globalization.CultureInfo.InvariantCulture)"),
      "uri" => ("global::System.Uri", $"new global::System.Uri({varName}, global::System.UriKind.RelativeOrAbsolute)"),
      "fileinfo" => ("global::System.IO.FileInfo", $"new global::System.IO.FileInfo({varName})"),
      "directoryinfo" => ("global::System.IO.DirectoryInfo", $"new global::System.IO.DirectoryInfo({varName})"),
      "ipaddress" => ("global::System.Net.IPAddress", $"global::System.Net.IPAddress.Parse({varName})"),
      "biginteger" => ("global::System.Numerics.BigInteger", $"global::System.Numerics.BigInteger.Parse({varName}, global::System.Globalization.NumberStyles.Integer, global::System.Globalization.CultureInfo.InvariantCulture)"),

      _ => null
    };
  }

  public static bool IsStringConstraint(string? constraint)
  {
    if (constraint is null)
      return false;

    string baseType = constraint.EndsWith('?', StringComparison.Ordinal) ? constraint[..^1] : constraint;
    return baseType.Equals("string", StringComparison.OrdinalIgnoreCase);
  }

  public static bool IsBuiltInType(string constraint)
  {
    return GetClrTypeName(constraint) is not null;
  }

  public static string? GetClrTypeName(string constraint)
  {
    return constraint.ToLowerInvariant() switch
    {
      "int" or "int32" => "global::System.Int32",
      "long" or "int64" => "global::System.Int64",
      "short" or "int16" => "global::System.Int16",
      "byte" => "global::System.Byte",
      "sbyte" => "global::System.SByte",
      "ushort" or "uint16" => "global::System.UInt16",
      "uint" or "uint32" => "global::System.UInt32",
      "ulong" or "uint64" => "global::System.UInt64",
      "float" or "single" => "global::System.Single",
      "double" => "global::System.Double",
      "decimal" => "global::System.Decimal",
      "bool" or "boolean" => "global::System.Boolean",
      "char" => "global::System.Char",
      "string" => "global::System.String",

      "guid" => "global::System.Guid",
      "datetime" => "global::System.DateTime",
      "datetimeoffset" => "global::System.DateTimeOffset",
      "timespan" => "global::System.TimeSpan",
      "dateonly" => "global::System.DateOnly",
      "timeonly" => "global::System.TimeOnly",
      "uri" => "global::System.Uri",
      "version" => "global::System.Version",
      "fileinfo" => "global::System.IO.FileInfo",
      "directoryinfo" => "global::System.IO.DirectoryInfo",
      "ipaddress" => "global::System.Net.IPAddress",
      "biginteger" => "global::System.Numerics.BigInteger",

      _ => null
    };
  }
}
