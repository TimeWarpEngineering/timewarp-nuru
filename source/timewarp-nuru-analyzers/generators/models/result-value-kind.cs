#region Purpose
// Generator model for whether a handler result can be null, read from the semantic model so the
// invoker emitter does not have to guess from a type name.
#endregion

#region Design
// The emitter knew only BCL value types by name, so a user enum or struct result got an
// `is not null` guard (CS0037) and a `?.ToString()` fallback (CS0023). The extractors classify the result
// type once from its ITypeSymbol and carry the kind as a plain enum, which keeps the model equatable for
// the incremental pipeline. Nullable<T> is a value type at the CLR level but can be null, so it is MaybeNull.
//
// C# cannot name an anonymous type, so generated code that declares `<anonymous type: ...> result`
// or registers it in [JsonSerializable(typeof(...))] does not compile, and System.Text.Json source generation
// cannot serialize it. A result whose type is or contains an anonymous type (new { ... }, List<anon>, anon[])
// is Anonymous: the extractor erases its type name to object, the invoker prints it through ToString(), and the
// JSON context task skips it. Anonymous types are reference types, so Anonymous results get the null guard.
#endregion

namespace TimeWarp.Nuru.Generators;

public enum ResultValueKind
{
  MaybeNull,

  ValueType,

  Enum,

  Anonymous
}

internal static class ResultValueKinds
{
  public static ResultValueKind Of(ITypeSymbol? typeSymbol)
  {
    if (typeSymbol is not null && ContainsAnonymousType(typeSymbol))
      return ResultValueKind.Anonymous;

    if (typeSymbol?.IsValueType != true)
      return ResultValueKind.MaybeNull;

    if (typeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
      return ResultValueKind.MaybeNull;

    return typeSymbol.TypeKind == TypeKind.Enum ? ResultValueKind.Enum : ResultValueKind.ValueType;
  }

  public static bool CanBeNull(ResultValueKind resultValueKind) =>
    resultValueKind is ResultValueKind.MaybeNull or ResultValueKind.Anonymous;

  public static bool ContainsAnonymousType(ITypeSymbol typeSymbol) => typeSymbol switch
  {
    { IsAnonymousType: true } => true,
    IArrayTypeSymbol arrayTypeSymbol => ContainsAnonymousType(arrayTypeSymbol.ElementType),
    INamedTypeSymbol namedTypeSymbol => namedTypeSymbol.TypeArguments.Any(ContainsAnonymousType)
      || (namedTypeSymbol.ContainingType is INamedTypeSymbol containerNamedTypeSymbol && ContainsAnonymousType(containerNamedTypeSymbol)),
    _ => false
  };
}
