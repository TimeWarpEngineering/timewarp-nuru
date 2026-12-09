#region Purpose
// Emits the parse of one string element into a built-in type, for the list paths: a typed catch-all,
// a repeated option, and a --json-args list.
#endregion

#region Design
// Built-in types are the TypeConversionMap set. Most have a TryParse condition
// (GetBuiltInTryConversion). Uri, FileInfo, and DirectoryInfo do not: Uri converts with
// Uri.TryCreate (RelativeOrAbsolute), and FileInfo and DirectoryInfo with their constructor inside a
// try/catch of Exception, the same construction the scalar emitters use. List paths must handle these
// three too, otherwise they report NURU_S010 on a list.
// The caller supplies the failure statements. They must leave the loop (return or break), so the
// parsed local is definitely assigned after the parse.
#endregion

namespace TimeWarp.Nuru.Generators;

internal static class BuiltInElementParse
{
  public static string? GetClrType(string baseType)
  {
    (string ClrType, string TryParseCondition)? tryParse =
      TypeConversionMap.GetBuiltInTryConversion(baseType, "__value", "__parsed");
    if (tryParse is not null)
      return tryParse.Value.ClrType;

    return baseType.ToLowerInvariant() switch
    {
      "uri" => "global::System.Uri",
      "fileinfo" => "global::System.IO.FileInfo",
      "directoryinfo" => "global::System.IO.DirectoryInfo",
      _ => null
    };
  }

  public static bool TryEmit(
    StringBuilder stringBuilder,
    string indent,
    string baseType,
    string inputExpression,
    string parsedVarName,
    IReadOnlyList<string> failStatements)
  {
    string? clrType = GetClrType(baseType);
    if (clrType is null)
      return false;

    stringBuilder.AppendLine($"{indent}{clrType} {parsedVarName};");

    (string ClrType, string TryParseCondition)? tryParse =
      TypeConversionMap.GetBuiltInTryConversion(baseType, inputExpression, parsedVarName);
    string lowered = baseType.ToLowerInvariant();
    if (tryParse is not null || lowered == "uri")
    {
      string condition = tryParse?.TryParseCondition
        ?? $"global::System.Uri.TryCreate({inputExpression}, global::System.UriKind.RelativeOrAbsolute, out {parsedVarName}) && {parsedVarName} is not null";
      stringBuilder.AppendLine($"{indent}if (!({condition}))");
      EmitFailBlock(stringBuilder, indent, failStatements);
      return true;
    }

    stringBuilder.AppendLine($"{indent}try");
    stringBuilder.AppendLine($"{indent}{{");
    stringBuilder.AppendLine($"{indent}  {parsedVarName} = new {clrType}({inputExpression});");
    stringBuilder.AppendLine($"{indent}}}");
    stringBuilder.AppendLine($"{indent}catch (global::System.Exception)");
    EmitFailBlock(stringBuilder, indent, failStatements);
    return true;
  }

  private static void EmitFailBlock(StringBuilder stringBuilder, string indent, IReadOnlyList<string> failStatements)
  {
    stringBuilder.AppendLine($"{indent}{{");
    foreach (string statement in failStatements)
      stringBuilder.AppendLine($"{indent}  {statement}");

    stringBuilder.AppendLine($"{indent}}}");
  }
}
