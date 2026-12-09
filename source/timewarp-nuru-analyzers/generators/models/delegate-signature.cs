#region Purpose
// Generator model for the delegate signature extracted from a Map() call, used to emit typed invokers.
#endregion

#region Design
// - `DelegateTypeInfo` is named to avoid a clash with `Microsoft.CodeAnalysis.TypeInfo`.
// - `FullName` is the fully qualified display name (e.g. `global::System.String`); `ShortName` is an
//   identifier-safe name (e.g. `String`, `IntArray`, `NullableInt`, `TaskString`).
// - `TaskResultType` is the T of `Task<T>` / `ValueTask<T>`, and null otherwise; `IsTask` is true for both
//   Task and ValueTask.
// - `UniqueIdentifier` joins the parameter short names with `_`, appends `Array` for array parameters and
//   `_Returns_<Name>` for non-void returns, and is `NoParams` when empty.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record DelegateSignature(
  EquatableArray<DelegateParameterInfo> Parameters,
  DelegateTypeInfo ReturnType,
  bool IsAsync,
  string UniqueIdentifier)
{
  public static string CreateIdentifier(EquatableArray<DelegateParameterInfo> parameters, DelegateTypeInfo returnType)
  {
    ArgumentNullException.ThrowIfNull(returnType);
    System.Text.StringBuilder sb = new();

    foreach (DelegateParameterInfo param in parameters)
    {
      if (sb.Length > 0)
        sb.Append('_');

      sb.Append(param.Type.ShortName);
      if (param.IsArray)
        sb.Append("Array");
    }

    if (returnType.FullName != "void")
    {
      sb.Append("_Returns_");
      sb.Append(returnType.ShortName);
    }

    return sb.Length > 0 ? sb.ToString() : "NoParams";
  }
}

public sealed record DelegateParameterInfo(
  string Name,
  DelegateTypeInfo Type,
  bool IsArray,
  bool IsNullable);

public sealed record DelegateTypeInfo(
  string FullName,
  string ShortName,
  bool IsVoid,
  bool IsTask,
  DelegateTypeInfo? TaskResultType)
{
  public static DelegateTypeInfo FromSymbol(ITypeSymbol symbol)
  {
    ArgumentNullException.ThrowIfNull(symbol);
    string fullName = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string shortName = GetShortName(symbol);
    bool isVoid = symbol.SpecialType == SpecialType.System_Void;
    bool isTask = IsTaskType(symbol, out ITypeSymbol? taskResultSymbol);
    DelegateTypeInfo? taskResultType = taskResultSymbol is not null
      ? FromSymbol(taskResultSymbol)
      : null;

    return new DelegateTypeInfo(fullName, shortName, isVoid, isTask, taskResultType);
  }

  private static string GetShortName(ITypeSymbol symbol)
  {
    if (symbol is IArrayTypeSymbol arrayType)
      return GetShortName(arrayType.ElementType) + "Array";

    if (symbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
        symbol is INamedTypeSymbol nullableType &&
        nullableType.TypeArguments.Length > 0)
    {
      return "Nullable" + GetShortName(nullableType.TypeArguments[0]);
    }

    if (symbol is INamedTypeSymbol namedType &&
        namedType.Name == "Task" &&
        namedType.TypeArguments.Length == 1)
    {
      return "Task" + GetShortName(namedType.TypeArguments[0]);
    }

    return symbol.SpecialType switch
    {
      SpecialType.System_Boolean => "Bool",
      SpecialType.System_Byte => "Byte",
      SpecialType.System_SByte => "SByte",
      SpecialType.System_Int16 => "Short",
      SpecialType.System_UInt16 => "UShort",
      SpecialType.System_Int32 => "Int",
      SpecialType.System_UInt32 => "UInt",
      SpecialType.System_Int64 => "Long",
      SpecialType.System_UInt64 => "ULong",
      SpecialType.System_Single => "Float",
      SpecialType.System_Double => "Double",
      SpecialType.System_Decimal => "Decimal",
      SpecialType.System_Char => "Char",
      SpecialType.System_String => "String",
      SpecialType.System_Object => "Object",
      _ => symbol.Name
    };
  }

  private static bool IsTaskType(ITypeSymbol symbol, out ITypeSymbol? resultType)
  {
    resultType = null;

    if (symbol is not INamedTypeSymbol namedType)
      return false;

    if (namedType.ContainingNamespace?.ToDisplayString() != "System.Threading.Tasks")
      return false;

    if (namedType.Name == "Task")
    {
      if (namedType.TypeArguments.Length == 1)
      {
        resultType = namedType.TypeArguments[0];
      }

      return true;
    }

    if (namedType.Name == "ValueTask")
    {
      if (namedType.TypeArguments.Length == 1)
      {
        resultType = namedType.TypeArguments[0];
      }

      return true;
    }

    return false;
  }
}

public sealed record RouteWithSignature(
  string Pattern,
  Location Location,
  DelegateSignature? Signature);
