#region Purpose
// Generator model for the delegate signature extracted from a Map() call, used to emit typed invokers.
#endregion

#region Design
// - `DelegateTypeInfo` is named to avoid a clash with `Microsoft.CodeAnalysis.TypeInfo`.
// - `FullName` is the fully qualified display name (e.g. `global::System.String`); `ShortName` is an
//   identifier-safe name (e.g. `String`, `IntArray`, `NullableInt`, `TaskString`).
// - `TaskResultDelegateTypeInfo` is the T of `Task<T>` / `ValueTask<T>`, and null otherwise; `IsTask` is true for both
//   Task and ValueTask.
// - `UniqueIdentifier` joins the parameter short names with `_`, appends `Array` for array parameters and
//   `_Returns_<Name>` for non-void returns, and is `NoParams` when empty.
#endregion

namespace TimeWarp.Nuru.Generators;

public sealed record DelegateSignature(
  EquatableArray<DelegateParameterInfo> ParametersEquatableArray,
  DelegateTypeInfo ReturnDelegateTypeInfo,
  bool IsAsync,
  string UniqueIdentifier)
{
  public static string CreateIdentifier(EquatableArray<DelegateParameterInfo> parametersEquatableArray, DelegateTypeInfo returnDelegateTypeInfo)
  {
    ArgumentNullException.ThrowIfNull(returnDelegateTypeInfo);
    System.Text.StringBuilder stringBuilder = new();

    foreach (DelegateParameterInfo delegateParameterInfo in parametersEquatableArray)
    {
      if (stringBuilder.Length > 0)
        stringBuilder.Append('_');

      stringBuilder.Append(delegateParameterInfo.DelegateTypeInfo.ShortName);
      if (delegateParameterInfo.IsArray)
        stringBuilder.Append("Array");
    }

    if (returnDelegateTypeInfo.FullName != "void")
    {
      stringBuilder.Append("_Returns_");
      stringBuilder.Append(returnDelegateTypeInfo.ShortName);
    }

    return stringBuilder.Length > 0 ? stringBuilder.ToString() : "NoParams";
  }
}

public sealed record DelegateParameterInfo(
  string Name,
  DelegateTypeInfo DelegateTypeInfo,
  bool IsArray,
  bool IsNullable);

public sealed record DelegateTypeInfo(
  string FullName,
  string ShortName,
  bool IsVoid,
  bool IsTask,
  DelegateTypeInfo? TaskResultDelegateTypeInfo)
{
  public static DelegateTypeInfo FromSymbol(ITypeSymbol typeSymbol)
  {
    ArgumentNullException.ThrowIfNull(typeSymbol);
    string fullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    string shortName = GetShortName(typeSymbol);
    bool isVoid = typeSymbol.SpecialType == SpecialType.System_Void;
    bool isTask = IsTaskType(typeSymbol, out ITypeSymbol? taskResultTypeSymbol);
    DelegateTypeInfo? taskResultDelegateTypeInfo = taskResultTypeSymbol is not null
      ? FromSymbol(taskResultTypeSymbol)
      : null;

    return new DelegateTypeInfo(fullName, shortName, isVoid, isTask, taskResultDelegateTypeInfo);
  }

  private static string GetShortName(ITypeSymbol typeSymbol)
  {
    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
      return GetShortName(arrayTypeSymbol.ElementType) + "Array";

    if (typeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
        typeSymbol is INamedTypeSymbol nullableNamedTypeSymbol &&
        nullableNamedTypeSymbol.TypeArguments.Length > 0)
    {
      return "Nullable" + GetShortName(nullableNamedTypeSymbol.TypeArguments[0]);
    }

    if (typeSymbol is INamedTypeSymbol namedTypeSymbol &&
        namedTypeSymbol.Name == "Task" &&
        namedTypeSymbol.TypeArguments.Length == 1)
    {
      return "Task" + GetShortName(namedTypeSymbol.TypeArguments[0]);
    }

    return typeSymbol.SpecialType switch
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
      _ => typeSymbol.Name
    };
  }

  private static bool IsTaskType(ITypeSymbol typeSymbol, out ITypeSymbol? resultTypeSymbol)
  {
    resultTypeSymbol = null;

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol)
      return false;

    if (namedTypeSymbol.ContainingNamespace?.ToDisplayString() != "System.Threading.Tasks")
      return false;

    if (namedTypeSymbol.Name == "Task")
    {
      if (namedTypeSymbol.TypeArguments.Length == 1)
      {
        resultTypeSymbol = namedTypeSymbol.TypeArguments[0];
      }

      return true;
    }

    if (namedTypeSymbol.Name == "ValueTask")
    {
      if (namedTypeSymbol.TypeArguments.Length == 1)
      {
        resultTypeSymbol = namedTypeSymbol.TypeArguments[0];
      }

      return true;
    }

    return false;
  }
}

public sealed record RouteWithSignature(
  string Pattern,
  Location Location,
  DelegateSignature? DelegateSignature);
